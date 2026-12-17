using System.Net;
using System.Text.Json;
using ApiTests.Support;
using SCADAHMI_API.Contracts.DTOs;

namespace ApiTests.Integration;

/// <summary>
/// Test class for the /api/commands endpoints. Raw JSON is posted so command
/// payload binding is exercised at the wire level. Covers every command
/// family, including state changes, version bumps, no-ops, unknown GUIDs, and
/// rejected payloads.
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

    /// <summary>
    /// Posting a set-lights-brightness command should update the light's
    /// target level and bump the snapshot version.
    /// </summary>
    [TestMethod]
    public async Task SetLightsBrightness_UpdatesTheTargetAndBumpsTheVersion()
    {
        // Arrange
        const double expectedBrightness = 42;
        Guid deviceGuid = await CreateLightsDeviceAsync("cmd-brightness-create"); //Used in assert
        int versionBefore = (await GetSnapshotAsync()).Version; //Used in assert
        int expectedVersion = versionBefore + 1;
        string json = $$$"""
            {
              "requestId": "cmd-brightness",
              "payload": {
                "lights": ["{{{deviceGuid}}}"],
                "brightness": {{{expectedBrightness}}}
              }
            }
            """;

        // Act
        HttpResponseMessage response = //Used in assert
            await PostJsonAsync("/api/commands/set-lights-brightness", json);

        // Assert
        Assert.AreEqual(HttpStatusCode.OK, response.StatusCode);
        DeviceSnapshotDto snapshot = await GetSnapshotAsync(); //Used in assert
        Assert.AreEqual(expectedVersion, snapshot.Version);
        LightsStateDto lights = DeviceOfType<LightsStateDto>(snapshot, deviceGuid); //Used in assert
        Assert.AreEqual(expectedBrightness, lights.TargetBrightness);
        Assert.IsTrue(lights.IsDimmed);
    }

    /// <summary>
    /// Posting a set-lights-brightness command outside 0 to 100 should return
    /// 400 without changing the light or the version.
    /// </summary>
    [TestMethod]
    public async Task SetLightsBrightness_OutOfRange_ReturnsBadRequest()
    {
        // Arrange
        Guid deviceGuid = await CreateLightsDeviceAsync("cmd-brightness-invalid-create");
        int versionBefore = (await GetSnapshotAsync()).Version; //Used in assert
        string json = $$$"""
            {
              "requestId": "cmd-brightness-invalid",
              "payload": {
                "lights": ["{{{deviceGuid}}}"],
                "brightness": 101
              }
            }
            """;

        // Act
        HttpResponseMessage response = //Used in assert
            await PostJsonAsync("/api/commands/set-lights-brightness", json);
        DeviceSnapshotDto snapshot = await GetSnapshotAsync(); //Used in assert

        // Assert
        Assert.AreEqual(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.AreEqual(versionBefore, snapshot.Version);
        LightsStateDto lights = DeviceOfType<LightsStateDto>(snapshot, deviceGuid); //Used in assert
        Assert.AreEqual(100, lights.TargetBrightness);
    }

    /// <summary>
    /// Posting a set-max-volume command below the current volume should pull
    /// the volume down with the maximum and bump the snapshot version.
    /// </summary>
    [TestMethod]
    public async Task SetMaxVolume_BelowTheCurrentVolume_PullsTheVolumeDown()
    {
        // Arrange
        const double expectedMaxVolume = 40;
        const double volumeBefore = 80;
        Guid deviceGuid = await CreateDeviceAsync(
            "cmd-max-volume-create",
            """{"$type":"stereoSpeaker","layout":"Center"}"""); //Used in assert
        HttpResponseMessage volumeResponse = await PostJsonAsync( //Used in assert
            "/api/commands/set-volume",
            $$$"""
            {
              "requestId": "cmd-max-volume-setup",
              "payload": {
                "speakers": ["{{{deviceGuid}}}"],
                "volume": {{{volumeBefore}}}
              }
            }
            """);
        int versionBefore = (await GetSnapshotAsync()).Version; //Used in assert
        int expectedVersion = versionBefore + 1;
        string json = $$$"""
            {
              "requestId": "cmd-max-volume",
              "payload": {
                "speakers": ["{{{deviceGuid}}}"],
                "maxVolume": {{{expectedMaxVolume}}}
              }
            }
            """;

        // Act
        HttpResponseMessage response = //Used in assert
            await PostJsonAsync("/api/commands/set-max-volume", json);

        // Assert
        // The setup volume was applied before the maximum was lowered.
        Assert.AreEqual(HttpStatusCode.OK, volumeResponse.StatusCode);

        // The maximum and the volume both moved down to the new limit.
        Assert.AreEqual(HttpStatusCode.OK, response.StatusCode);
        DeviceSnapshotDto snapshot = await GetSnapshotAsync(); //Used in assert
        Assert.AreEqual(expectedVersion, snapshot.Version);
        StereoSpeakerStateDto speaker =
            DeviceOfType<StereoSpeakerStateDto>(snapshot, deviceGuid); //Used in assert
        Assert.AreEqual(expectedMaxVolume, speaker.MaxVolume);
        Assert.AreEqual(expectedMaxVolume, speaker.Volume);
    }

    /// <summary>
    /// Posting a set-volume command above the speaker's maximum should hold
    /// the volume at that maximum and bump the snapshot version.
    /// </summary>
    [TestMethod]
    public async Task SetVolume_ClampsToTheMaximum()
    {
        // Arrange
        const double expectedMaxVolume = 40;
        Guid deviceGuid = await CreateDeviceAsync(
            "cmd-volume-create",
            """{"$type":"stereoSpeaker","layout":"Center","maxVolume":40}"""); //Used in assert
        int versionBefore = (await GetSnapshotAsync()).Version; //Used in assert
        int expectedVersion = versionBefore + 1;
        string json = $$$"""
            {
              "requestId": "cmd-volume",
              "payload": {
                "speakers": ["{{{deviceGuid}}}"],
                "volume": 80
              }
            }
            """;

        // Act
        HttpResponseMessage response = //Used in assert
            await PostJsonAsync("/api/commands/set-volume", json);

        // Assert
        Assert.AreEqual(HttpStatusCode.OK, response.StatusCode);
        DeviceSnapshotDto snapshot = await GetSnapshotAsync(); //Used in assert
        Assert.AreEqual(expectedVersion, snapshot.Version);
        StereoSpeakerStateDto speaker =
            DeviceOfType<StereoSpeakerStateDto>(snapshot, deviceGuid); //Used in assert
        Assert.AreEqual(expectedMaxVolume, speaker.MaxVolume);
        Assert.AreEqual(expectedMaxVolume, speaker.Volume);
    }

    /// <summary>
    /// Posting a set-volume command below zero should return 400 without
    /// changing the speaker or the version.
    /// </summary>
    [TestMethod]
    public async Task SetVolume_Negative_ReturnsBadRequest()
    {
        // Arrange
        Guid deviceGuid = await CreateDeviceAsync(
            "cmd-volume-negative-create",
            """{"$type":"stereoSpeaker","layout":"Center"}"""); //Used in assert
        int versionBefore = (await GetSnapshotAsync()).Version; //Used in assert
        string json = $$$"""
            {
              "requestId": "cmd-volume-negative",
              "payload": {
                "speakers": ["{{{deviceGuid}}}"],
                "volume": -1
              }
            }
            """;

        // Act
        HttpResponseMessage response = //Used in assert
            await PostJsonAsync("/api/commands/set-volume", json);
        DeviceSnapshotDto snapshot = await GetSnapshotAsync(); //Used in assert

        // Assert
        Assert.AreEqual(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.AreEqual(versionBefore, snapshot.Version);
        StereoSpeakerStateDto speaker =
            DeviceOfType<StereoSpeakerStateDto>(snapshot, deviceGuid); //Used in assert
        Assert.AreEqual(0, speaker.Volume);
    }

    /// <summary>
    /// Posting a set-projector-power command should turn the projector on and
    /// bump the snapshot version.
    /// </summary>
    [TestMethod]
    public async Task SetProjectorPower_TurnsTheProjectorOn()
    {
        // Arrange
        Guid deviceGuid = await CreateDeviceAsync(
            "cmd-projector-power-create",
            """{"$type":"projector"}"""); //Used in assert
        int versionBefore = (await GetSnapshotAsync()).Version; //Used in assert
        int expectedVersion = versionBefore + 1;
        string json = $$$"""
            {
              "requestId": "cmd-projector-power",
              "payload": {
                "projectors": ["{{{deviceGuid}}}"],
                "powerOn": true
              }
            }
            """;

        // Act
        HttpResponseMessage response = //Used in assert
            await PostJsonAsync("/api/commands/set-projector-power", json);

        // Assert
        Assert.AreEqual(HttpStatusCode.OK, response.StatusCode);
        DeviceSnapshotDto snapshot = await GetSnapshotAsync(); //Used in assert
        Assert.AreEqual(expectedVersion, snapshot.Version);
        ProjectorStateDto projector =
            DeviceOfType<ProjectorStateDto>(snapshot, deviceGuid); //Used in assert
        Assert.IsTrue(projector.PowerOn);
    }

    /// <summary>
    /// Posting a set-projector-brightness command to a projector that is on
    /// should update the target and bump the snapshot version.
    /// </summary>
    [TestMethod]
    public async Task SetProjectorBrightness_WhenOn_UpdatesTheTarget()
    {
        // Arrange
        const double expectedBrightness = 55;
        Guid deviceGuid = await CreateDeviceAsync(
            "cmd-projector-brightness-create",
            """{"$type":"projector"}"""); //Used in assert
        await PostJsonAsync("/api/commands/set-projector-power", $$$"""
            {
              "requestId": "cmd-projector-brightness-power",
              "payload": { "projectors": ["{{{deviceGuid}}}"], "powerOn": true }
            }
            """);
        int versionBefore = (await GetSnapshotAsync()).Version; //Used in assert
        int expectedVersion = versionBefore + 1;
        string json = $$$"""
            {
              "requestId": "cmd-projector-brightness",
              "payload": {
                "projectors": ["{{{deviceGuid}}}"],
                "brightness": {{{expectedBrightness}}}
              }
            }
            """;

        // Act
        HttpResponseMessage response = //Used in assert
            await PostJsonAsync("/api/commands/set-projector-brightness", json);

        // Assert
        Assert.AreEqual(HttpStatusCode.OK, response.StatusCode);
        DeviceSnapshotDto snapshot = await GetSnapshotAsync(); //Used in assert
        Assert.AreEqual(expectedVersion, snapshot.Version);
        ProjectorStateDto projector =
            DeviceOfType<ProjectorStateDto>(snapshot, deviceGuid); //Used in assert
        Assert.IsTrue(projector.PowerOn);
        Assert.AreEqual(expectedBrightness, projector.TargetBrightness);
    }

    /// <summary>
    /// Posting a set-projector-brightness command to an off projector should
    /// return 400 without changing the target or the version.
    /// </summary>
    [TestMethod]
    public async Task SetProjectorBrightness_WhenOff_ReturnsBadRequest()
    {
        // Arrange
        Guid deviceGuid = await CreateDeviceAsync(
            "cmd-projector-off-create",
            """{"$type":"projector"}"""); //Used in assert
        int versionBefore = (await GetSnapshotAsync()).Version; //Used in assert
        string json = $$$"""
            {
              "requestId": "cmd-projector-off",
              "payload": {
                "projectors": ["{{{deviceGuid}}}"],
                "brightness": 55
              }
            }
            """;

        // Act
        HttpResponseMessage response = //Used in assert
            await PostJsonAsync("/api/commands/set-projector-brightness", json);
        DeviceSnapshotDto snapshot = await GetSnapshotAsync(); //Used in assert

        // Assert
        Assert.AreEqual(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.AreEqual(versionBefore, snapshot.Version);
        ProjectorStateDto projector =
            DeviceOfType<ProjectorStateDto>(snapshot, deviceGuid); //Used in assert
        Assert.IsFalse(projector.PowerOn);
        Assert.AreEqual(80, projector.TargetBrightness);
    }

    /// <summary>
    /// Posting a set-ac-target command should update the target temperature
    /// and bump the snapshot version.
    /// </summary>
    [TestMethod]
    public async Task SetAirConditionerTarget_UpdatesTheTarget()
    {
        // Arrange
        const double expectedTargetTemperature = 19;
        Guid deviceGuid = await CreateDeviceAsync(
            "cmd-ac-target-create",
            """{"$type":"airConditioner","targetTemperature":21}"""); //Used in assert
        int versionBefore = (await GetSnapshotAsync()).Version; //Used in assert
        int expectedVersion = versionBefore + 1;
        string json = $$$"""
            {
              "requestId": "cmd-ac-target",
              "payload": {
                "airConditioners": ["{{{deviceGuid}}}"],
                "targetTemperature": {{{expectedTargetTemperature}}}
              }
            }
            """;

        // Act
        HttpResponseMessage response = //Used in assert
            await PostJsonAsync("/api/commands/set-ac-target", json);

        // Assert
        Assert.AreEqual(HttpStatusCode.OK, response.StatusCode);
        DeviceSnapshotDto snapshot = await GetSnapshotAsync(); //Used in assert
        Assert.AreEqual(expectedVersion, snapshot.Version);
        AirConditionerStateDto airConditioner =
            DeviceOfType<AirConditionerStateDto>(snapshot, deviceGuid); //Used in assert
        Assert.AreEqual(expectedTargetTemperature, airConditioner.TargetTemperature);
    }

    /// <summary>
    /// Posting a set-ac-target command outside 16 to 30 C should return 400
    /// without changing the target or the version.
    /// </summary>
    /// <param name="target">The rejected target temperature, in degrees Celsius.</param>
    [TestMethod]
    [DataRow(15.0)]
    [DataRow(31.0)]
    public async Task SetAirConditionerTarget_OutOfRange_ReturnsBadRequest(double target)
    {
        // Arrange
        Guid deviceGuid = await CreateDeviceAsync(
            "cmd-ac-target-invalid-create",
            """{"$type":"airConditioner","targetTemperature":21}"""); //Used in assert
        int versionBefore = (await GetSnapshotAsync()).Version; //Used in assert
        string json = $$$"""
            {
              "requestId": "cmd-ac-target-invalid",
              "payload": {
                "airConditioners": ["{{{deviceGuid}}}"],
                "targetTemperature": {{{JsonSerializer.Serialize(target)}}}
              }
            }
            """;

        // Act
        HttpResponseMessage response = //Used in assert
            await PostJsonAsync("/api/commands/set-ac-target", json);
        DeviceSnapshotDto snapshot = await GetSnapshotAsync(); //Used in assert

        // Assert
        Assert.AreEqual(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.AreEqual(versionBefore, snapshot.Version);
        AirConditionerStateDto airConditioner =
            DeviceOfType<AirConditionerStateDto>(snapshot, deviceGuid); //Used in assert
        Assert.AreEqual(21, airConditioner.TargetTemperature);
    }

    /// <summary>
    /// Posting a new command with an empty GUID list should return 400 without
    /// changing the version.
    /// </summary>
    /// <param name="path">The command route.</param>
    /// <param name="payload">The command payload with an empty GUID list.</param>
    [TestMethod]
    [DataRow("set-lights-brightness", """{"lights":[],"brightness":50}""")]
    [DataRow("set-max-volume", """{"speakers":[],"maxVolume":50}""")]
    [DataRow("set-volume", """{"speakers":[],"volume":50}""")]
    [DataRow("set-projector-power", """{"projectors":[],"powerOn":true}""")]
    [DataRow("set-projector-brightness", """{"projectors":[],"brightness":50}""")]
    [DataRow("set-ac-target", """{"airConditioners":[],"targetTemperature":21}""")]
    public async Task NewCommands_EmptyGuidList_ReturnBadRequest(string path, string payload)
    {
        // Arrange
        int versionBefore = (await GetSnapshotAsync()).Version; //Used in assert
        string json = $$"""{"requestId":"cmd-empty-guid","payload":{{payload}}}""";

        // Act
        HttpResponseMessage response = //Used in assert
            await PostJsonAsync($"/api/commands/{path}", json);

        // Assert
        Assert.AreEqual(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.AreEqual(versionBefore, (await GetSnapshotAsync()).Version);
    }

    /// <summary>
    /// Posting a set-seat-occupied command should update the seat and bump the version.
    /// </summary>
    [TestMethod]
    public async Task SetSeatOccupied_UpdatesSeatAndBumpsVersion()
    {
        // Arrange
        Guid seatGuid = await CreateSeatAsync("cmd-seat-create");
        int versionBefore = (await GetSnapshotAsync()).Version;
        string json = $$"""
            {
              "requestId": "cmd-seat",
              "payload": { "seats": { "{{seatGuid}}": true } }
            }
            """;

        // Act
        HttpResponseMessage response = await PostJsonAsync("/api/commands/set-seat-occupied", json);
        DeviceSnapshotDto snapshot = await GetSnapshotAsync();

        // Assert
        Assert.AreEqual(HttpStatusCode.OK, response.StatusCode);
        Assert.AreEqual(versionBefore + 1, snapshot.Version);
        SeatStateDto seat = (SeatStateDto)snapshot.MotionSenseables.Single(s => s.Guid == seatGuid);
        Assert.IsTrue(seat.SeatedOn);
    }

    /// <summary>
    /// Posting a set-door-open command should update the door and bump the version.
    /// </summary>
    [TestMethod]
    public async Task SetEntranceDoorOpen_UpdatesDoorAndBumpsVersion()
    {
        // Arrange
        Guid doorGuid = await CreateEntranceDoorAsync("cmd-door-create");
        int versionBefore = (await GetSnapshotAsync()).Version;
        string json = $$"""
            {
              "requestId": "cmd-door",
              "payload": { "doors": { "{{doorGuid}}": true } }
            }
            """;

        // Act
        HttpResponseMessage response = await PostJsonAsync("/api/commands/set-door-open", json);
        DeviceSnapshotDto snapshot = await GetSnapshotAsync();

        // Assert
        Assert.AreEqual(HttpStatusCode.OK, response.StatusCode);
        Assert.AreEqual(versionBefore + 1, snapshot.Version);
        EntranceDoorStateDto door = (EntranceDoorStateDto)snapshot.MotionSenseables.Single(s => s.Guid == doorGuid);
        Assert.IsTrue(door.Opened);
        Assert.AreEqual(1, door.ChangeCount);
    }

    /// <summary>
    /// Posting set-seat-occupied with an empty payload should return 400.
    /// </summary>
    [TestMethod]
    public async Task SetSeatOccupied_EmptyPayload_ReturnsBadRequest()
    {
        string json = """{"requestId":"cmd-seat-empty","payload":{"seats":{}}}""";
        HttpResponseMessage response = await PostJsonAsync("/api/commands/set-seat-occupied", json);
        Assert.AreEqual(HttpStatusCode.BadRequest, response.StatusCode);
    }

    /// <summary>
    /// When a seat is observed by a motion sensor, a manual seat-occupied command
    /// during a playing show should trigger motion behavior (lights raise).
    /// </summary>
    [TestMethod]
    public async Task SetSeatOccupied_ObservedBySensorDuringShow_RaisesLights()
    {
        // Arrange
        Guid lightsGuid = await CreateLightsDeviceAsync("cmd-motion-lights");
        Guid sensorGuid = await CreateMotionSensorAsync("cmd-motion-sensor");
        Guid seatGuid = await CreateSeatAsync("cmd-motion-seat");
        await PostJsonAsync("/api/motionsenseable/observe",
            "{" + $"\"requestId\":\"obs\",\"sensorGuid\":\"{sensorGuid}\",\"senseableGuid\":\"{seatGuid}\"" + "}");
        await PostJsonAsync("/api/show/start", """{"requestId":"start"}""");

        // Act
        HttpResponseMessage response = await PostJsonAsync("/api/commands/set-seat-occupied",
            "{" + $"\"requestId\":\"seat\",\"payload\":{{\"seats\":{{\"{seatGuid}\":true}}}}" + "}");
        DeviceSnapshotDto snapshot = await GetSnapshotAsync();

        // Assert
        Assert.AreEqual(HttpStatusCode.OK, response.StatusCode);
        LightsStateDto lights = DeviceOfType<LightsStateDto>(snapshot, lightsGuid);
        Assert.AreEqual(SCADAHMI_Project.LightsManager.MOTION_LEVEL, lights.TargetBrightness);
    }

    /// <summary>
    /// When a seat is not observed by any sensor, a manual seat-occupied command
    /// should not trigger motion behavior.
    /// </summary>
    [TestMethod]
    public async Task SetSeatOccupied_NotObserved_DoesNotTriggerMotionBehavior()
    {
        // Arrange
        Guid lightsGuid = await CreateLightsDeviceAsync("cmd-unobserved-lights");
        Guid seatGuid = await CreateSeatAsync("cmd-unobserved-seat");
        await PostJsonAsync("/api/show/start", """{"requestId":"start"}""");
        // After show start lights are dimmed.
        DeviceSnapshotDto dimmed = await GetSnapshotAsync();
        double dimLevel = DeviceOfType<LightsStateDto>(dimmed, lightsGuid).TargetBrightness;

        // Act
        HttpResponseMessage response = await PostJsonAsync("/api/commands/set-seat-occupied",
            "{" + $"\"requestId\":\"seat\",\"payload\":{{\"seats\":{{\"{seatGuid}\":true}}}}" + "}");
        DeviceSnapshotDto snapshot = await GetSnapshotAsync();

        // Assert
        Assert.AreEqual(HttpStatusCode.OK, response.StatusCode);
        LightsStateDto lights = DeviceOfType<LightsStateDto>(snapshot, lightsGuid);
        Assert.AreEqual(dimLevel, lights.TargetBrightness);
        Assert.AreEqual(SCADAHMI_Project.LightsManager.DIM_LEVEL, lights.TargetBrightness);
    }

    /// <summary>
    /// Posting a new command with only an unknown GUID should still succeed
    /// without changing the version.
    /// </summary>
    /// <param name="path">The command route.</param>
    /// <param name="payloadTemplate">The payload with a {guid} placeholder.</param>
    [TestMethod]
    [DataRow("set-lights-brightness", """{"lights":["{guid}"],"brightness":50}""")]
    [DataRow("set-max-volume", """{"speakers":["{guid}"],"maxVolume":50}""")]
    [DataRow("set-volume", """{"speakers":["{guid}"],"volume":50}""")]
    [DataRow("set-projector-power", """{"projectors":["{guid}"],"powerOn":true}""")]
    [DataRow("set-projector-brightness", """{"projectors":["{guid}"],"brightness":50}""")]
    [DataRow("set-ac-target", """{"airConditioners":["{guid}"],"targetTemperature":21}""")]
    public async Task NewCommands_UnknownGuid_StillSucceeds(string path, string payloadTemplate)
    {
        // Arrange
        string payload = payloadTemplate.Replace("{guid}", Guid.NewGuid().ToString());
        int versionBefore = (await GetSnapshotAsync()).Version; //Used in assert
        string json = $$"""{"requestId":"cmd-unknown-guid","payload":{{payload}}}""";

        // Act
        HttpResponseMessage response = //Used in assert
            await PostJsonAsync($"/api/commands/{path}", json);

        // Assert
        Assert.AreEqual(HttpStatusCode.OK, response.StatusCode);
        Assert.AreEqual(versionBefore, (await GetSnapshotAsync()).Version);
    }

    /// <summary>
    /// Gets the typed device state for a GUID from a snapshot.
    /// </summary>
    /// <typeparam name="T">The expected device state DTO type.</typeparam>
    /// <param name="snapshot">The snapshot containing the device.</param>
    /// <param name="deviceGuid">The device's GUID.</param>
    private static T DeviceOfType<T>(DeviceSnapshotDto snapshot, Guid deviceGuid)
        where T : DeviceStateDto =>
        (T)snapshot.Devices.Single(entry => entry.Guid == deviceGuid);

    private async Task<Guid> CreateSeatAsync(string requestId)
    {
        HttpResponseMessage response = await PostJsonAsync("/api/motionsenseable/create", $$"""
            {
              "requestId": {{JsonSerializer.Serialize(requestId)}},
              "payload": { "$type": "seat", "position": { "x": 0, "y": 0, "z": 0 } }
            }
            """);
        Assert.AreEqual(HttpStatusCode.OK, response.StatusCode);
        return (await ReadJsonAsync(response)).GetProperty("data").GetProperty("guid").GetGuid();
    }

    private async Task<Guid> CreateEntranceDoorAsync(string requestId)
    {
        HttpResponseMessage response = await PostJsonAsync("/api/motionsenseable/create", $$"""
            {
              "requestId": {{JsonSerializer.Serialize(requestId)}},
              "payload": { "$type": "entranceDoor", "opened": false }
            }
            """);
        Assert.AreEqual(HttpStatusCode.OK, response.StatusCode);
        return (await ReadJsonAsync(response)).GetProperty("data").GetProperty("guid").GetGuid();
    }

    private async Task<Guid> CreateMotionSensorAsync(string requestId)
    {
        HttpResponseMessage response = await PostJsonAsync("/api/devices/create", $$"""
            {
              "requestId": {{JsonSerializer.Serialize(requestId)}},
              "payload": { "$type": "motionSensor" }
            }
            """);
        Assert.AreEqual(HttpStatusCode.OK, response.StatusCode);
        return (await ReadJsonAsync(response)).GetProperty("data").GetProperty("guid").GetGuid();
    }
}
