using System.Net;
using System.Text.Json;
using ApiTests.Support;
using SCADAHMI_API.Contracts.DTOs;

namespace ApiTests.Integration;

/// <summary>
/// Test class for the /api/commands endpoints. Raw JSON is posted so command
/// payload binding is exercised at the wire level. Covers state changes,
/// version bumps, no-ops, unknown GUIDs, and rejected payloads.
/// </summary>
[TestCategory("Integration")]
[TestClass]
public sealed class CommandsEndpointTests : ApiTestBase
{
    /// <summary>
    /// Posting a set-message command with a known HelloDevice GUID should update
    /// that device and bump the snapshot version.
    /// </summary>
    [TestMethod]
    public async Task SetMessage_UpdatesTheDeviceAndBumpsTheVersion()
    {
        // Arrange
        const string expectedMessage = "changed";
        Guid deviceGuid = await CreateHelloDeviceAsync("cmd-set-create"); //Used in assert
        int versionBefore = (await GetSnapshotAsync()).Version; //Used in assert
        int expectedVersion = versionBefore + 1;
        string json = $$$"""
            {
              "requestId": "cmd-set",
              "payload": { "messages": { "{{{deviceGuid}}}": "{{{expectedMessage}}}" } }
            }
            """;

        // Act
        HttpResponseMessage response = //Used in assert
            await PostJsonAsync("/api/commands/set-message", json);

        // Assert
        // The command endpoint accepted the request.
        Assert.AreEqual(HttpStatusCode.OK, response.StatusCode);
        Assert.IsTrue((await ReadJsonAsync(response)).GetProperty("success").GetBoolean());

        // The snapshot shows the version bump and the updated message.
        DeviceSnapshotDto snapshot = await GetSnapshotAsync(); //Used in assert
        Assert.AreEqual(expectedVersion, snapshot.Version);
        HelloDeviceStateDto device = //Used in assert
            (HelloDeviceStateDto)snapshot.Devices.Single(entry => entry.Guid == deviceGuid);
        Assert.AreEqual(expectedMessage, device.Message);
    }

    /// <summary>
    /// Posting a set-message command where the message is unchanged should
    /// return 200 without bumping the version.
    /// </summary>
    [TestMethod]
    public async Task SetMessage_NoOp_ReturnsOkWithoutBumpingTheVersion()
    {
        // Arrange
        const string unchangedMessage = "same message";
        Guid deviceGuid = await CreateHelloDeviceAsync("cmd-noop-create", unchangedMessage);
        int versionBefore = (await GetSnapshotAsync()).Version; //Used in assert
        string json = $$$"""
            {
              "requestId": "cmd-noop",
              "payload": { "messages": { "{{{deviceGuid}}}": "{{{unchangedMessage}}}" } }
            }
            """;

        // Act
        HttpResponseMessage response = //Used in assert
            await PostJsonAsync("/api/commands/set-message", json);

        // Assert
        Assert.AreEqual(HttpStatusCode.OK, response.StatusCode);
        Assert.AreEqual(versionBefore, (await GetSnapshotAsync()).Version);
    }

    /// <summary>
    /// Posting a set-message command with an empty messages map should
    /// return 400.
    /// </summary>
    [TestMethod]
    public async Task SetMessage_EmptyPayload_ReturnsBadRequest()
    {
        // Arrange
        string json = """{"requestId":"cmd-empty","payload":{"messages":{}}}""";

        // Act
        HttpResponseMessage response = //Used in assert
            await PostJsonAsync("/api/commands/set-message", json);

        // Assert
        Assert.AreEqual(HttpStatusCode.BadRequest, response.StatusCode);
    }

    /// <summary>
    /// Posting a rename command with a known device GUID should update that
    /// device's name.
    /// </summary>
    [TestMethod]
    public async Task Rename_UpdatesTheDeviceName()
    {
        // Arrange
        const string expectedName = "Renamed";
        Guid deviceGuid = await CreateHelloDeviceAsync("cmd-rename-create"); //Used in assert
        string json = $$$"""
            {
              "requestId": "cmd-rename",
              "payload": { "deviceNames": { "{{{deviceGuid}}}": "{{{expectedName}}}" } }
            }
            """;

        // Act
        HttpResponseMessage response = //Used in assert
            await PostJsonAsync("/api/commands/rename-device", json);

        // Assert
        Assert.AreEqual(HttpStatusCode.OK, response.StatusCode);
        DeviceSnapshotDto snapshot = await GetSnapshotAsync(); //Used in assert
        Assert.AreEqual(expectedName,
            snapshot.Devices.Single(entry => entry.Guid == deviceGuid).Name);
    }

    /// <summary>
    /// Posting a rename command with an unknown GUID should return 200 without
    /// changing the version.
    /// </summary>
    [TestMethod]
    public async Task Rename_UnknownGuid_StillSucceedsWithoutChangingTheVersion()
    {
        // Arrange
        await CreateHelloDeviceAsync("cmd-rename-missing-create");
        int versionBefore = (await GetSnapshotAsync()).Version; //Used in assert
        Guid unknownGuid = Guid.NewGuid();
        string json = $$$"""
            {
              "requestId": "cmd-rename-missing",
              "payload": { "deviceNames": { "{{{unknownGuid}}}": "Nobody" } }
            }
            """;

        // Act
        HttpResponseMessage response = //Used in assert
            await PostJsonAsync("/api/commands/rename-device", json);

        // Assert
        Assert.AreEqual(HttpStatusCode.OK, response.StatusCode);
        Assert.AreEqual(versionBefore, (await GetSnapshotAsync()).Version);
    }

    /// <summary>
    /// Posting a print-messages command should return 200 without bumping
    /// the version.
    /// </summary>
    [TestMethod]
    public async Task PrintMessages_ReturnsOkWithoutBumpingTheVersion()
    {
        // Arrange
        await CreateHelloDeviceAsync("cmd-print-create");
        int versionBefore = (await GetSnapshotAsync()).Version; //Used in assert
        string json = """{"requestId":"cmd-print"}""";

        // Act
        HttpResponseMessage response = //Used in assert
            await PostJsonAsync("/api/commands/print-messages", json);

        // Assert
        Assert.AreEqual(HttpStatusCode.OK, response.StatusCode);
        Assert.AreEqual(versionBefore, (await GetSnapshotAsync()).Version);
    }

    /// <summary>
    /// Posting a set-lights-rgb command with only red supplied should change
    /// red and preserve green and blue.
    /// </summary>
    [TestMethod]
    public async Task SetLightsRGB_ChangesOnlyTheSuppliedChannels()
    {
        // Arrange
        const byte defaultChannel = 255;
        const byte expectedRed = 1;
        Guid deviceGuid = await CreateLightsDeviceAsync(
            "cmd-rgb-create",
            red: defaultChannel,
            green: defaultChannel,
            blue: defaultChannel); //Used in assert
        string json = $$$"""
            {
              "requestId": "cmd-rgb",
              "payload": {
                "lights": ["{{{deviceGuid}}}"],
                "red": {{{expectedRed}}},
                "green": null,
                "blue": null
              }
            }
            """;

        // Act
        HttpResponseMessage response = //Used in assert
            await PostJsonAsync("/api/commands/set-lights-rgb", json);

        // Assert
        Assert.AreEqual(HttpStatusCode.OK, response.StatusCode);
        DeviceSnapshotDto snapshot = await GetSnapshotAsync(); //Used in assert
        LightsStateDto lights = //Used in assert
            (LightsStateDto)snapshot.Devices.Single(entry => entry.Guid == deviceGuid);
        Assert.AreEqual(expectedRed, lights.Red);
        Assert.AreEqual(defaultChannel, lights.Green);
        Assert.AreEqual(defaultChannel, lights.Blue);
    }

    /// <summary>
    /// Posting a set-lights-rgb command where the values are unchanged should
    /// return 200 without bumping the version.
    /// </summary>
    [TestMethod]
    public async Task SetLightsRGB_NoOp_DoesNotBumpTheVersion()
    {
        // Arrange
        const byte currentRed = 1;
        const byte currentGreen = 2;
        const byte currentBlue = 3;
        Guid deviceGuid = await CreateLightsDeviceAsync(
            "cmd-rgb-noop-create",
            red: currentRed,
            green: currentGreen,
            blue: currentBlue);
        int versionBefore = (await GetSnapshotAsync()).Version; //Used in assert
        string json = $$$"""
            {
              "requestId": "cmd-rgb-noop",
              "payload": {
                "lights": ["{{{deviceGuid}}}"],
                "red": {{{currentRed}}},
                "green": {{{currentGreen}}},
                "blue": {{{currentBlue}}}
              }
            }
            """;

        // Act
        HttpResponseMessage response = //Used in assert
            await PostJsonAsync("/api/commands/set-lights-rgb", json);

        // Assert
        Assert.AreEqual(HttpStatusCode.OK, response.StatusCode);
        Assert.AreEqual(versionBefore, (await GetSnapshotAsync()).Version);
    }

    /// <summary>
    /// Posting a set-lights-rgb command with an unknown GUID should return 200
    /// without changing the version.
    /// </summary>
    [TestMethod]
    public async Task SetLightsRGB_UnknownGuid_StillSucceedsWithoutChangingTheVersion()
    {
        // Arrange
        await CreateLightsDeviceAsync("cmd-rgb-missing-create");
        int versionBefore = (await GetSnapshotAsync()).Version; //Used in assert
        Guid unknownGuid = Guid.NewGuid();
        string json = $$$"""
            {
              "requestId": "cmd-rgb-missing",
              "payload": {
                "lights": ["{{{unknownGuid}}}"],
                "red": 1,
                "green": 2,
                "blue": 3
              }
            }
            """;

        // Act
        HttpResponseMessage response = //Used in assert
            await PostJsonAsync("/api/commands/set-lights-rgb", json);

        // Assert
        Assert.AreEqual(HttpStatusCode.OK, response.StatusCode);
        Assert.AreEqual(versionBefore, (await GetSnapshotAsync()).Version);
    }
}
