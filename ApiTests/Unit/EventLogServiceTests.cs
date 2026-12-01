using System.Text.Json;
using ApiTests.Support;
using Microsoft.Extensions.Logging;
using SCADAHMI_API.Contracts.Requests;
using SCADAHMI_API.Contracts.Requests.Command;
using SCADAHMI_API.Contracts.Requests.CreateDevice;
using SCADAHMI_API.Contracts.Responses;
using SCADAHMI_API.Data;
using SCADAHMI_API.Services;
using SCADAHMI_Project;

namespace ApiTests.Unit;

/// <summary>
/// Test class for EventLogService, which turns API responses and CommandBus
/// events into EventLogEntry objects for the EventLogQueue. Covers the fields
/// recorded for each event type, request ID selection, and how serialization
/// failures are handled.
/// </summary>
[TestCategory("Unit")]
[TestClass]
public sealed class EventLogServiceTests
{
    /// <summary>
    /// Version passed to the three EnqueueRequest tests that have no version
    /// change: EnqueueRequest_PrefersTheResponseRequestId,
    /// EnqueueRequest_FallsBackToTheRequestId, and
    /// EnqueueRequest_BothIdsBlank_UsesEmptyString.
    /// </summary>
    private const int InitialVersion = 0;

    /// <summary>
    /// Enqueuing a create-device request with its response should populate an
    /// ApiEvent with the request and response JSON and no command event.
    /// </summary>
    [TestMethod]
    public void EnqueueRequest_PopulatesTheApiEvent()
    {
        // Arrange
        const int expectedStatusCode = 200;
        const string expectedRequestId = "request-1";
        const string expectedMessage = "hello";
        TimeSpan expectedOffset = TimeSpan.Zero;
        EventLogQueue queue = new();
        EventLogService service = new(queue, new TestLogger<EventLogService>());
        CreateDeviceRequest request = new(
            expectedRequestId,
            new CreateHelloDevicePayload(expectedMessage));
        ApiResponse response = new(expectedRequestId, true, new { device = "one" });

        // Act
        service.EnqueueRequest(request, response, expectedStatusCode, 4);

        // Assert
        // The service queued one API event, with no command event, and all fields populated.
        Assert.IsTrue(queue.TryRead(out EventLogEntry? entry));
        ApiEvent apiEvent = entry!.ApiEvent!; //Used in assert
        Assert.IsNull(entry.CommandEvent);
        Assert.AreEqual(expectedRequestId, apiEvent.RequestId);
        Assert.AreEqual(nameof(CreateDeviceRequest), apiEvent.RequestType);
        Assert.IsTrue(apiEvent.Success);
        Assert.AreEqual(expectedStatusCode, apiEvent.StatusCode);
        Assert.AreEqual(4, apiEvent.Version);
        Assert.IsNull(apiEvent.Error);
        Assert.AreEqual(expectedOffset, apiEvent.OccurredAt.Offset);

        // The stored request JSON keeps the discriminator and message.
        using JsonDocument requestJson = JsonDocument.Parse(apiEvent.RequestJson);
        Assert.AreEqual("helloDevice",
            requestJson.RootElement.GetProperty("payload").GetProperty("$type").GetString());
        Assert.AreEqual(expectedMessage,
            requestJson.RootElement.GetProperty("payload").GetProperty("message").GetString());

        // The stored response JSON keeps the request ID and omits errors.
        using JsonDocument responseJson = JsonDocument.Parse(apiEvent.ResponseJson!);
        Assert.AreEqual(expectedRequestId,
            responseJson.RootElement.GetProperty("requestId").GetString());
        Assert.IsFalse(responseJson.RootElement.TryGetProperty("error", out _));
    }

    /// <summary>
    /// Enqueuing a request where the response has an ID should use the
    /// response ID as the recorded request ID.
    /// </summary>
    [TestMethod]
    public void EnqueueRequest_PrefersTheResponseRequestId()
    {
        // Arrange
        const int expectedStatusCode = 200;
        const string expectedRequestId = "from-response";
        EventLogQueue queue = new();
        EventLogService service = new(queue, new TestLogger<EventLogService>());

        // Act
        service.EnqueueRequest(
            new PrintHelloDeviceMessageRequest("from-request"),
            new ApiResponse(expectedRequestId, true),
            expectedStatusCode,
            InitialVersion);

        // Assert
        Assert.IsTrue(queue.TryRead(out EventLogEntry? entry));
        Assert.AreEqual(expectedRequestId, entry!.ApiEvent!.RequestId);
    }

    /// <summary>
    /// Enqueuing a request where the response ID is blank should fall back to
    /// the request ID.
    /// </summary>
    [TestMethod]
    public void EnqueueRequest_FallsBackToTheRequestId()
    {
        // Arrange
        const int expectedStatusCode = 200;
        const string expectedRequestId = "from-request";
        EventLogQueue queue = new();
        EventLogService service = new(queue, new TestLogger<EventLogService>());

        // Act
        service.EnqueueRequest(
            new PrintHelloDeviceMessageRequest(expectedRequestId),
            new ApiResponse("", true),
            expectedStatusCode,
            InitialVersion);

        // Assert
        Assert.IsTrue(queue.TryRead(out EventLogEntry? entry));
        Assert.AreEqual(expectedRequestId, entry!.ApiEvent!.RequestId);
    }

    /// <summary>
    /// Enqueuing a request where both IDs are blank should record an empty
    /// request ID.
    /// </summary>
    [TestMethod]
    public void EnqueueRequest_BothIdsBlank_UsesEmptyString()
    {
        // Arrange
        const int expectedStatusCode = 200;
        const string expectedRequestId = "";
        EventLogQueue queue = new();
        EventLogService service = new(queue, new TestLogger<EventLogService>());

        // Act
        service.EnqueueRequest(
            new PrintHelloDeviceMessageRequest(null),
            new ApiResponse(" ", true),
            expectedStatusCode,
            InitialVersion);

        // Assert
        Assert.IsTrue(queue.TryRead(out EventLogEntry? entry));
        Assert.AreEqual(expectedRequestId, entry!.ApiEvent!.RequestId);
    }

    /// <summary>
    /// Enqueuing a command with set-message args should populate a
    /// CommandEvent with the command type, version, version-changed flag,
    /// and serialized args.
    /// </summary>
    [TestMethod]
    public void EnqueueCommand_PopulatesTheCommandEvent()
    {
        // Arrange
        const int expectedVersion = 7;
        const string expectedMessage = "changed";
        EventLogQueue queue = new();
        EventLogService service = new(queue, new TestLogger<EventLogService>());
        DeviceRegistry registry = new();
        HelloDevice device = new(); //Used in assert
        registry.Subscribe(device);

        // Act
        service.EnqueueCommand(new CommandExecutedEventArgs(
            new SetHelloDeviceCommand(),
            new SetHelloDeviceCommandArgs([(device, expectedMessage)]),
            registry,
            expectedVersion,
            true));

        // Assert
        Assert.IsTrue(queue.TryRead(out EventLogEntry? entry));
        CommandEvent commandEvent = entry!.CommandEvent!; //Used in assert
        Assert.IsNull(entry.ApiEvent);
        Assert.AreEqual(nameof(SetHelloDeviceCommand), commandEvent.CommandType);
        Assert.AreEqual(expectedVersion, commandEvent.Version);
        Assert.IsTrue(commandEvent.VersionChanged);
        StringAssert.Contains(commandEvent.ArgsJson, device.Guid.ToString());
        StringAssert.Contains(commandEvent.ArgsJson, expectedMessage);
    }

    /// <summary>
    /// Enqueuing a rename command where the args are keyed by GUID should
    /// serialize those GUIDs into ArgsJson.
    /// </summary>
    [TestMethod]
    public void EnqueueCommand_RenameArgsSerializeAsGuids()
    {
        // Arrange
        const string expectedName = "Renamed";
        EventLogQueue queue = new();
        EventLogService service = new(queue, new TestLogger<EventLogService>());
        DeviceRegistry registry = new();
        HelloDevice device = new(); //Used in assert
        registry.Subscribe(device);

        // Act
        service.EnqueueCommand(new CommandExecutedEventArgs(
            new RenameDeviceCommand(),
            new RenameDeviceCommandArgs(new Dictionary<Guid, string>
            {
                [device.Guid] = expectedName
            }),
            registry,
            2,
            true));

        // Assert
        Assert.IsTrue(queue.TryRead(out EventLogEntry? entry));
        StringAssert.Contains(entry!.CommandEvent!.ArgsJson, device.Guid.ToString());
        StringAssert.Contains(entry.CommandEvent.ArgsJson, expectedName);
    }

    /// <summary>
    /// Enqueuing a command with unserializable args should drop the entry and
    /// log an error.
    /// </summary>
    [TestMethod]
    public void EnqueueCommand_SerializationFailure_IsLoggedAndDropped()
    {
        // Arrange
        EventLogQueue queue = new();
        TestLogger<EventLogService> logger = new(); //Used in assert
        EventLogService service = new(queue, logger);

        // Act
        service.EnqueueCommand(new CommandExecutedEventArgs(
            new BadCommand(),
            new BadArgs(new Dictionary<Device, string>
            {
                [new HelloDevice()] = "unserializable"
            }),
            new DeviceRegistry(),
            1,
            false));

        // Assert
        Assert.IsFalse(queue.TryRead(out _));
        Assert.HasCount(1, logger.Entries);
        Assert.AreEqual(LogLevel.Error, logger.Entries[0].Level);
    }

    /// <summary>
    /// Minimal ICommand used by EnqueueCommand_SerializationFailure_IsLoggedAndDropped().
    /// </summary>
    private sealed class BadCommand : ICommand
    {
    }

    /// <summary>
    /// CommandArgs holding a Device-keyed dictionary that cannot be serialized.
    /// Used by EnqueueCommand_SerializationFailure_IsLoggedAndDropped().
    /// </summary>
    private sealed record BadArgs(Dictionary<Device, string> Devices) : CommandArgs;
}
