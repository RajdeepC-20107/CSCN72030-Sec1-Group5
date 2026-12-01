using System.Net;
using System.Threading.Channels;
using ApiTests.Support;
using Microsoft.AspNetCore.Http.Connections;
using Microsoft.AspNetCore.SignalR.Client;
using SCADAHMI_API.Contracts.DTOs;
using SCADAHMI_API.Contracts.Hubs;

namespace ApiTests.System;

/// <summary>
/// Test class for the end-to-end realtime path. A real SignalR client connects
/// to the in-process host, API calls change the device registry, and the
/// notifier pushes snapshots back over the hub connection.
/// </summary>
[TestCategory("System")]
[TestClass]
public sealed class RealtimeSystemTests : ApiTestBase
{
    /// <summary>
    /// Buffers snapshots pushed by the hub. Used by
    /// Connecting_ReceivesTheCurrentSnapshot(), CreatingADevice_PushesANewSnapshot(),
    /// RunningACommand_PushesTheUpdatedState(), and RemovingADevice_PushesAnEmptySnapshot()
    /// through NextSnapshotAsync().
    /// </summary>
    private readonly Channel<DeviceSnapshotDto> snapshots =
        Channel.CreateUnbounded<DeviceSnapshotDto>();

    /// <summary>
    /// The SignalR client started before and disposed after every test in this
    /// class. Used by ConnectAsync(), DisconnectAsync(), and all four test
    /// methods through the test lifecycle.
    /// </summary>
    private HubConnection connection = null!;

    /// <summary>
    /// Starts a real SignalR client over the test server's handler before each
    /// test in this class. Used by Connecting_ReceivesTheCurrentSnapshot(),
    /// CreatingADevice_PushesANewSnapshot(), RunningACommand_PushesTheUpdatedState(),
    /// and RemovingADevice_PushesAnEmptySnapshot().
    /// </summary>
    [TestInitialize]
    public async Task ConnectAsync()
    {
        connection = new HubConnectionBuilder()
            .WithUrl(new Uri(Factory.Server.BaseAddress, "hub"), options =>
            {
                // TestServer has no real socket, so use the HTTP long-polling transport.
                options.Transports = HttpTransportType.LongPolling;
                options.HttpMessageHandlerFactory = _ => Factory.Server.CreateHandler();
            })
            .Build();

        // Register before starting: the hub sends the first snapshot immediately.
        connection.On<DeviceSnapshotDto>(
            nameof(IDeviceClient.DevicesChanged),
            snapshot => snapshots.Writer.TryWrite(snapshot));

        await connection.StartAsync();
    }

    /// <summary>
    /// Disposes the SignalR client after each test in this class. Used by
    /// Connecting_ReceivesTheCurrentSnapshot(), CreatingADevice_PushesANewSnapshot(),
    /// RunningACommand_PushesTheUpdatedState(), and RemovingADevice_PushesAnEmptySnapshot().
    /// </summary>
    [TestCleanup]
    public async Task DisconnectAsync()
    {
        await connection.DisposeAsync();
    }

    /// <summary>
    /// Connecting a SignalR client where the device registry is empty should
    /// receive the current zero-version snapshot.
    /// </summary>
    [TestMethod]
    public async Task Connecting_ReceivesTheCurrentSnapshot()
    {
        // Arrange
        const int expectedVersion = 0;
        // ConnectAsync() has already started the client on a fresh host.

        // Act
        DeviceSnapshotDto snapshot = await NextSnapshotAsync( //Used in assert
            s => s.Version == expectedVersion);

        // Assert
        // The initial snapshot is empty at version zero.
        Assert.AreEqual(expectedVersion, snapshot.Version);
        Assert.IsEmpty(snapshot.Devices);
    }

    /// <summary>
    /// Creating a HelloDevice where a client is already connected should push
    /// a version 1 snapshot containing that device and its message.
    /// </summary>
    [TestMethod]
    public async Task CreatingADevice_PushesANewSnapshot()
    {
        // Arrange
        const string expectedMessage = "live";
        const int expectedVersion = 1;
        // ConnectAsync() has already started the client on a fresh host.

        // Act
        await NextSnapshotAsync(s => s.Version == 0);
        Guid deviceGuid = await CreateHelloDeviceAsync("realtime-create", expectedMessage); //Used in assert
        DeviceSnapshotDto snapshot = await NextSnapshotAsync( //Used in assert
            s => s.Version == expectedVersion);

        // Assert
        // The pushed snapshot contains only the newly created device.
        HelloDeviceStateDto hello = (HelloDeviceStateDto)snapshot.Devices.Single(); //Used in assert
        Assert.AreEqual(deviceGuid, hello.Guid);
        Assert.AreEqual(expectedMessage, hello.Message);
    }

    /// <summary>
    /// Running a set-message command where the target device already exists
    /// should push a version 2 snapshot with the updated message.
    /// </summary>
    [TestMethod]
    public async Task RunningACommand_PushesTheUpdatedState()
    {
        // Arrange
        const string expectedMessage = "updated live";
        const int expectedVersion = 2;
        Guid deviceGuid = await CreateHelloDeviceAsync("realtime-set-create"); //Used in assert
        await NextSnapshotAsync(s => s.Version == 1);

        // Act
        HttpResponseMessage response = //Used in assert
            await PostJsonAsync("/api/commands/set-message",
                $$$"""
                {
                  "requestId": "realtime-set",
                  "payload": { "messages": { "{{{deviceGuid}}}": "{{{expectedMessage}}}" } }
                }
                """);
        DeviceSnapshotDto snapshot = await NextSnapshotAsync( //Used in assert
            s => s.Version == expectedVersion);

        // Assert
        // The command request was accepted.
        Assert.AreEqual(HttpStatusCode.OK, response.StatusCode);

        // The pushed snapshot carries the updated message for that device.
        HelloDeviceStateDto hello = //Used in assert
            (HelloDeviceStateDto)snapshot.Devices.Single(entry => entry.Guid == deviceGuid);
        Assert.AreEqual(expectedMessage, hello.Message);
    }

    /// <summary>
    /// Removing a HelloDevice where it is the only registered device should
    /// push a version 2 snapshot with no devices.
    /// </summary>
    [TestMethod]
    public async Task RemovingADevice_PushesAnEmptySnapshot()
    {
        // Arrange
        const int expectedVersion = 2;
        Guid deviceGuid = await CreateHelloDeviceAsync("realtime-remove-create");
        await NextSnapshotAsync(s => s.Version == 1);

        // Act
        HttpResponseMessage response = //Used in assert
            await PostJsonAsync("/api/devices/remove",
                $$$"""
                {
                  "requestId": "realtime-remove",
                  "payload": { "$type": "helloDevice", "guid": "{{{deviceGuid}}}" }
                }
                """);
        DeviceSnapshotDto snapshot = await NextSnapshotAsync( //Used in assert
            s => s.Version == expectedVersion);

        // Assert
        // The remove request was accepted.
        Assert.AreEqual(HttpStatusCode.OK, response.StatusCode);

        // The pushed snapshot is empty after the only device was removed.
        Assert.IsEmpty(snapshot.Devices);
    }

    /// <summary>
    /// Reads buffered snapshots until one satisfies the predicate. Used by
    /// Connecting_ReceivesTheCurrentSnapshot(), CreatingADevice_PushesANewSnapshot(),
    /// RunningACommand_PushesTheUpdatedState(), and RemovingADevice_PushesAnEmptySnapshot().
    /// </summary>
    /// <param name="predicate">The condition the next snapshot must satisfy.</param>
    /// <param name="timeoutMilliseconds">How long to wait for a matching snapshot.</param>
    /// <returns>The first snapshot that satisfies the predicate.</returns>
    /// <exception cref="AssertFailedException">
    /// Thrown when no matching snapshot arrives before the timeout.
    /// </exception>
    private async Task<DeviceSnapshotDto> NextSnapshotAsync(
        Func<DeviceSnapshotDto, bool> predicate,
        int timeoutMilliseconds = 5_000)
    {
        using CancellationTokenSource timeout = new(timeoutMilliseconds);

        try
        {
            while (true)
            {
                DeviceSnapshotDto snapshot =
                    await snapshots.Reader.ReadAsync(timeout.Token);

                if (predicate(snapshot))
                {
                    return snapshot;
                }
            }
        }
        catch (OperationCanceledException ex)
        {
            throw new AssertFailedException(
                $"No matching snapshot arrived within {timeoutMilliseconds} ms.", ex);
        }
    }
}
