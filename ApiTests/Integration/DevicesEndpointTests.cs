using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using ApiTests.Support;
using SCADAHMI_API.Contracts.DTOs;
using SCADAHMI_Project;

namespace ApiTests.Integration;

/// <summary>
/// Test class for the /api/devices endpoints. Covers creating and removing
/// every device type, the discriminator and null-payload rejections, invalid
/// speaker positions and air-conditioner targets, and the since-based
/// snapshot response.
/// </summary>
[TestCategory("Integration")]
[TestClass]
public sealed class DevicesEndpointTests : ApiTestBase
{
    /// <summary>
    /// Creating a HelloDevice with a message should return the device in the
    /// response and add it to the snapshot at version 1.
    /// </summary>
    [TestMethod]
    public async Task Create_HelloDevice_ReturnsTheDeviceAndSnapshotEntry()
    {
        // Arrange
        const string expectedType = "helloDevice";
        const string expectedMessage = "hello";
        const int expectedVersion = 1;
        const int expectedDeviceCount = 1;
        string json = $$$"""
            {"requestId":"create-hello","payload":{"$type":"{{{expectedType}}}","message":"{{{expectedMessage}}}"}}
            """;

        // Act
        HttpResponseMessage response = //Used in assert
            await PostJsonAsync("/api/devices/create", json);

        // Assert
        // The response describes the created HelloDevice.
        Assert.AreEqual(HttpStatusCode.OK, response.StatusCode);
        JsonElement body = await ReadJsonAsync(response); //Used in assert
        Assert.IsTrue(body.GetProperty("success").GetBoolean());
        Assert.AreEqual(expectedType, body.GetProperty("data").GetProperty("$type").GetString());
        Assert.AreEqual(expectedMessage,
            body.GetProperty("data").GetProperty("message").GetString());

        // The snapshot contains that device at version 1.
        DeviceSnapshotDto? snapshot = //Used in assert
            await Client.GetFromJsonAsync<DeviceSnapshotDto>("/api/devices", JsonOptions);
        Assert.IsNotNull(snapshot);
        Assert.AreEqual(expectedVersion, snapshot.Version);
        Assert.HasCount(expectedDeviceCount, snapshot.Devices);
        Assert.AreEqual(guid(body), snapshot.Devices[0].Guid);
    }

    /// <summary>
    /// Creating Lights where all colour and brightness fields are null should
    /// return the device defaults.
    /// </summary>
    [TestMethod]
    public async Task Create_LightsWithNulls_UsesTheDeviceDefaults()
    {
        // Arrange
        const int expectedMinimumBrightness = 10;
        const int expectedMaximumBrightness = 100;
        const int expectedDefaultChannel = 255;
        string json = """
            {
              "requestId": "create-lights",
              "payload": {
                "$type": "lights",
                "minimumBrightness": null,
                "maximumBrightness": null,
                "red": null,
                "green": null,
                "blue": null
              }
            }
            """;

        // Act
        HttpResponseMessage response = //Used in assert
            await PostJsonAsync("/api/devices/create", json);

        // Assert
        Assert.AreEqual(HttpStatusCode.OK, response.StatusCode);
        JsonElement data = (await ReadJsonAsync(response)).GetProperty("data"); //Used in assert
        Assert.AreEqual("lights", data.GetProperty("$type").GetString());
        Assert.AreEqual(expectedMinimumBrightness, data.GetProperty("minimumBrightness").GetInt32());
        Assert.AreEqual(expectedMaximumBrightness, data.GetProperty("maximumBrightness").GetInt32());
        Assert.AreEqual(expectedDefaultChannel, data.GetProperty("red").GetInt32());
        Assert.AreEqual(expectedDefaultChannel, data.GetProperty("green").GetInt32());
        Assert.AreEqual(expectedDefaultChannel, data.GetProperty("blue").GetInt32());
        Assert.IsFalse(data.GetProperty("isDimmed").GetBoolean());
    }

    /// <summary>
    /// Creating Lights with explicit brightness and RGB values should return
    /// those values.
    /// </summary>
    [TestMethod]
    public async Task Create_LightsWithValues_AppliesThem()
    {
        // Arrange
        const int expectedMinimumBrightness = 20;
        const int expectedMaximumBrightness = 80;
        const int expectedRed = 1;
        const int expectedGreen = 2;
        const int expectedBlue = 3;
        string json = $$$"""
            {
              "requestId": "create-lights-values",
              "payload": {
                "$type": "lights",
                "minimumBrightness": {{{expectedMinimumBrightness}}},
                "maximumBrightness": {{{expectedMaximumBrightness}}},
                "red": {{{expectedRed}}},
                "green": {{{expectedGreen}}},
                "blue": {{{expectedBlue}}}
              }
            }
            """;

        // Act
        HttpResponseMessage response = //Used in assert
            await PostJsonAsync("/api/devices/create", json);

        // Assert
        Assert.AreEqual(HttpStatusCode.OK, response.StatusCode);
        JsonElement data = (await ReadJsonAsync(response)).GetProperty("data"); //Used in assert
        Assert.AreEqual(expectedMinimumBrightness, data.GetProperty("minimumBrightness").GetInt32());
        Assert.AreEqual(expectedMaximumBrightness, data.GetProperty("maximumBrightness").GetInt32());
        Assert.AreEqual(expectedRed, data.GetProperty("red").GetInt32());
        Assert.AreEqual(expectedGreen, data.GetProperty("green").GetInt32());
        Assert.AreEqual(expectedBlue, data.GetProperty("blue").GetInt32());
    }

    /// <summary>
    /// Creating a StereoSpeaker with null layout and max volume should
    /// return the device defaults.
    /// </summary>
    [TestMethod]
    public async Task Create_StereoSpeakerWithNulls_UsesTheDeviceDefaults()
    {
        // Arrange
        const double expectedMaxVolume = 100;
        string json = """
            {
              "requestId": "create-speaker-nulls",
              "payload": {
                "$type": "stereoSpeaker",
                "layout": null,
                "maxVolume": null
              }
            }
            """;

        // Act
        HttpResponseMessage response = //Used in assert
            await PostJsonAsync("/api/devices/create", json);

        // Assert
        Assert.AreEqual(HttpStatusCode.OK, response.StatusCode);
        JsonElement data = (await ReadJsonAsync(response)).GetProperty("data"); //Used in assert
        Assert.AreEqual("stereoSpeaker", data.GetProperty("$type").GetString());
        Assert.AreEqual(SpeakerPlacements.FrontLeft.Position.X, data.GetProperty("position").GetProperty("x").GetDouble());
        Assert.AreEqual(SpeakerPlacements.FrontLeft.Position.Y, data.GetProperty("position").GetProperty("y").GetDouble());
        Assert.AreEqual(SpeakerPlacements.FrontLeft.Position.Z, data.GetProperty("position").GetProperty("z").GetDouble());
        Assert.AreEqual(expectedMaxVolume, data.GetProperty("maxVolume").GetDouble());
        Assert.AreEqual(0, data.GetProperty("volume").GetDouble());
    }

    /// <summary>
    /// Creating a StereoSpeaker with a layout and max volume should return
    /// those values with the device defaults for the sampled state.
    /// </summary>
    [TestMethod]
    public async Task Create_StereoSpeakerWithValues_AppliesThem()
    {
        // Arrange
        const double expectedMaxVolume = 50;
        string json = """
            {
              "requestId": "create-speaker-values",
              "payload": {
                "$type": "stereoSpeaker",
                "layout": "Center",
                "maxVolume": 50
              }
            }
            """;

        // Act
        HttpResponseMessage response = //Used in assert
            await PostJsonAsync("/api/devices/create", json);

        // Assert
        Assert.AreEqual(HttpStatusCode.OK, response.StatusCode);
        JsonElement data = (await ReadJsonAsync(response)).GetProperty("data"); //Used in assert
        Assert.AreEqual("stereoSpeaker", data.GetProperty("$type").GetString());
        Assert.AreEqual("StereoSpeaker", data.GetProperty("name").GetString());
        Assert.AreEqual(SpeakerPlacements.Center.Position.X, data.GetProperty("position").GetProperty("x").GetDouble());
        Assert.AreEqual(SpeakerPlacements.Center.Focus.X, data.GetProperty("focusPosition").GetProperty("x").GetDouble());
        Assert.AreEqual(expectedMaxVolume, data.GetProperty("maxVolume").GetDouble());
        Assert.AreEqual(0, data.GetProperty("volume").GetDouble());
        Assert.IsFalse(data.TryGetProperty("lastReading", out _));
    }

    /// <summary>
    /// Creating a Projector without arguments should return the device
    /// defaults before any data-file sample.
    /// </summary>
    [TestMethod]
    public async Task Create_ProjectorWithDefaults_ReturnsTheDefaults()
    {
        // Arrange
        const double expectedTargetBrightness = 80;
        const double expectedFocus = 50;
        string json = """{"requestId":"create-projector","payload":{"$type":"projector"}}""";

        // Act
        HttpResponseMessage response = //Used in assert
            await PostJsonAsync("/api/devices/create", json);

        // Assert
        Assert.AreEqual(HttpStatusCode.OK, response.StatusCode);
        JsonElement data = (await ReadJsonAsync(response)).GetProperty("data"); //Used in assert
        Assert.AreEqual("projector", data.GetProperty("$type").GetString());
        Assert.AreEqual("Projector", data.GetProperty("name").GetString());
        Assert.IsFalse(data.GetProperty("powerOn").GetBoolean());
        Assert.AreEqual(0, data.GetProperty("brightness").GetDouble());
        Assert.AreEqual(expectedTargetBrightness, data.GetProperty("targetBrightness").GetDouble());
        Assert.AreEqual(expectedFocus, data.GetProperty("focus").GetDouble());
        Assert.IsFalse(data.TryGetProperty("lastReading", out _));
    }

    /// <summary>
    /// Creating an AirConditioner without arguments should return the device
    /// defaults before any data-file sample.
    /// </summary>
    [TestMethod]
    public async Task Create_AirConditionerWithDefaults_ReturnsTheDefaults()
    {
        // Arrange
        const double expectedTargetTemperature = 21;
        string json = """
            {"requestId":"create-ac-defaults","payload":{"$type":"airConditioner"}}
            """;

        // Act
        HttpResponseMessage response = //Used in assert
            await PostJsonAsync("/api/devices/create", json);

        // Assert
        Assert.AreEqual(HttpStatusCode.OK, response.StatusCode);
        JsonElement data = (await ReadJsonAsync(response)).GetProperty("data"); //Used in assert
        Assert.AreEqual("airConditioner", data.GetProperty("$type").GetString());
        Assert.AreEqual("AirConditioner", data.GetProperty("name").GetString());
        Assert.AreEqual(0, data.GetProperty("temperature").GetDouble());
        Assert.AreEqual(expectedTargetTemperature,
            data.GetProperty("targetTemperature").GetDouble());
        Assert.AreEqual("Off", data.GetProperty("mode").GetString());
    }

    /// <summary>
    /// Creating an AirConditioner with a valid target should apply it and
    /// return the device defaults for the sampled state.
    /// </summary>
    [TestMethod]
    public async Task Create_AirConditionerWithTarget_AppliesIt()
    {
        // Arrange
        const double expectedTargetTemperature = 19;
        string json = """
            {
              "requestId": "create-ac",
              "payload": {
                "$type": "airConditioner",
                "targetTemperature": 19
              }
            }
            """;

        // Act
        HttpResponseMessage response = //Used in assert
            await PostJsonAsync("/api/devices/create", json);

        // Assert
        Assert.AreEqual(HttpStatusCode.OK, response.StatusCode);
        JsonElement data = (await ReadJsonAsync(response)).GetProperty("data"); //Used in assert
        Assert.AreEqual("airConditioner", data.GetProperty("$type").GetString());
        Assert.AreEqual("AirConditioner", data.GetProperty("name").GetString());
        Assert.AreEqual(0, data.GetProperty("temperature").GetDouble());
        Assert.AreEqual(expectedTargetTemperature,
            data.GetProperty("targetTemperature").GetDouble());
        Assert.AreEqual("Off", data.GetProperty("mode").GetString());
        Assert.IsFalse(data.TryGetProperty("lastReading", out _));
    }

    /// <summary>
    /// Creating an AirConditioner with a target outside 16 to 30 C should
    /// return 400 and register nothing.
    /// </summary>
    /// <param name="target">The rejected target temperature, in degrees Celsius.</param>
    [TestMethod]
    [DataRow(15.9)]
    [DataRow(30.1)]
    public async Task Create_AirConditionerWithTargetOutsideTheRange_ReturnsBadRequest(double target)
    {
        // Arrange
        string json = $$$"""
            {
              "requestId": "create-ac-invalid",
              "payload": {
                "$type": "airConditioner",
                "targetTemperature": {{{JsonSerializer.Serialize(target)}}}
              }
            }
            """;

        // Act
        HttpResponseMessage response = //Used in assert
            await PostJsonAsync("/api/devices/create", json);
        DeviceSnapshotDto snapshot = await GetSnapshotAsync(); //Used in assert

        // Assert
        Assert.AreEqual(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.IsEmpty(snapshot.Devices);
        Assert.AreEqual(0, snapshot.Version);
    }

    /// <summary>
    /// Creating a MotionSensor without arguments should return an empty seat
    /// list before any data-file sample.
    /// </summary>
    [TestMethod]
    public async Task Create_MotionSensor_ReturnsAnEmptySeatList()
    {
        // Arrange
        string json = """{"requestId":"create-sensor","payload":{"$type":"motionSensor"}}""";

        // Act
        HttpResponseMessage response = //Used in assert
            await PostJsonAsync("/api/devices/create", json);

        // Assert
        Assert.AreEqual(HttpStatusCode.OK, response.StatusCode);
        JsonElement data = (await ReadJsonAsync(response)).GetProperty("data"); //Used in assert
        Assert.AreEqual("motionSensor", data.GetProperty("$type").GetString());
        Assert.AreEqual("MotionSensor", data.GetProperty("name").GetString());
        Assert.AreEqual(0, data.GetProperty("occupiedSeats").GetArrayLength());
        Assert.IsFalse(data.TryGetProperty("lastReading", out _));
    }

    /// <summary>
    /// Creating a StereoSpeaker with a layout that is not one of the known
    /// layouts should return 400.
    /// </summary>
    /// <param name="layout">The rejected layout name.</param>
    [TestMethod]
    [DataRow("Middle")]
    [DataRow("FrontLeft,Center")]
    [DataRow("1")]
    public async Task Create_StereoSpeakerWithInvalidLayout_ReturnsBadRequest(string layout)
    {
        // Arrange
        string json = $$$"""
            {
              "requestId": "create-speaker-invalid",
              "payload": {
                "$type": "stereoSpeaker",
                "layout": {{{JsonSerializer.Serialize(layout)}}}
              }
            }
            """;

        // Act
        HttpResponseMessage response = //Used in assert
            await PostJsonAsync("/api/devices/create", json);

        // Assert
        Assert.AreEqual(HttpStatusCode.BadRequest, response.StatusCode);
    }

    /// <summary>
    /// Creating a device with an unknown discriminator should return 400.
    /// </summary>
    [TestMethod]
    public async Task Create_UnknownDiscriminator_ReturnsBadRequest()
    {
        // Arrange
        string json = """{"requestId":"create-unknown","payload":{"$type":"unknown"}}""";

        // Act
        HttpResponseMessage response = //Used in assert
            await PostJsonAsync("/api/devices/create", json);

        // Assert
        Assert.AreEqual(HttpStatusCode.BadRequest, response.StatusCode);
    }

    /// <summary>
    /// Creating a device with a null payload should return 400 with a failure
    /// response and an error message.
    /// </summary>
    [TestMethod]
    public async Task Create_NullPayload_ReturnsBadRequest()
    {
        // Arrange
        string json = """{"requestId":"create-null","payload":null}""";

        // Act
        HttpResponseMessage response = //Used in assert
            await PostJsonAsync("/api/devices/create", json);

        // Assert
        Assert.AreEqual(HttpStatusCode.BadRequest, response.StatusCode);
        JsonElement body = await ReadJsonAsync(response); //Used in assert
        Assert.IsFalse(body.GetProperty("success").GetBoolean());
        Assert.IsFalse(string.IsNullOrWhiteSpace(body.GetProperty("error").GetString()));
    }

    /// <summary>
    /// Removing an existing device should return 200 and leave the snapshot
    /// with no devices.
    /// </summary>
    [TestMethod]
    public async Task Remove_ExistingDevice_RemovesIt()
    {
        // Arrange
        Guid deviceGuid = await CreateHelloDeviceAsync("remove-one-create");
        string json = $$$"""{"requestId":"remove-one","payload":{"$type":"helloDevice","guid":"{{{deviceGuid}}}"}}""";

        // Act
        HttpResponseMessage response = //Used in assert
            await PostJsonAsync("/api/devices/remove", json);

        // Assert
        Assert.AreEqual(HttpStatusCode.OK, response.StatusCode);
        DeviceSnapshotDto? snapshot = //Used in assert
            await Client.GetFromJsonAsync<DeviceSnapshotDto>("/api/devices", JsonOptions);
        Assert.IsNotNull(snapshot);
        Assert.IsEmpty(snapshot.Devices);
    }

    /// <summary>
    /// Removing an existing device of each new type should return 200 and
    /// leave the snapshot empty.
    /// </summary>
    /// <param name="discriminator">The device's wire discriminator.</param>
    /// <param name="createPayload">The JSON payload used to create it.</param>
    [TestMethod]
    [DataRow("lights", """{"$type":"lights"}""")]
    [DataRow("stereoSpeaker", """{"$type":"stereoSpeaker","layout":"Center"}""")]
    [DataRow("projector", """{"$type":"projector"}""")]
    [DataRow("airConditioner", """{"$type":"airConditioner","targetTemperature":19}""")]
    [DataRow("motionSensor", """{"$type":"motionSensor"}""")]
    public async Task Remove_EachNewDeviceType_RemovesIt(
        string discriminator,
        string createPayload)
    {
        // Arrange
        Guid deviceGuid = await CreateDeviceAsync(
            $"remove-{discriminator}-create", createPayload);
        string json = $$"""
            {
              "requestId": "remove-new",
              "payload": { "$type": "{{discriminator}}", "guid": "{{deviceGuid}}" }
            }
            """;

        // Act
        HttpResponseMessage response = //Used in assert
            await PostJsonAsync("/api/devices/remove", json);
        DeviceSnapshotDto snapshot = await GetSnapshotAsync(); //Used in assert

        // Assert
        Assert.AreEqual(HttpStatusCode.OK, response.StatusCode);
        Assert.IsEmpty(snapshot.Devices);
    }

    /// <summary>
    /// Removing a device with the wrong device type should return 404 with an
    /// error naming the GUID.
    /// </summary>
    [TestMethod]
    public async Task Remove_WrongDeviceType_ReturnsNotFound()
    {
        // Arrange
        Guid deviceGuid = await CreateHelloDeviceAsync("remove-wrong-create"); //Used in assert
        string json = $$$"""{"requestId":"remove-wrong-type","payload":{"$type":"lights","guid":"{{{deviceGuid}}}"}}""";

        // Act
        HttpResponseMessage response = //Used in assert
            await PostJsonAsync("/api/devices/remove", json);

        // Assert
        Assert.AreEqual(HttpStatusCode.NotFound, response.StatusCode);
        JsonElement body = await ReadJsonAsync(response); //Used in assert
        StringAssert.Contains(body.GetProperty("error").GetString(), deviceGuid.ToString());
    }

    /// <summary>
    /// Removing a device with an unknown GUID should return 404.
    /// </summary>
    [TestMethod]
    public async Task Remove_UnknownGuid_ReturnsNotFound()
    {
        // Arrange
        Guid unknownGuid = Guid.NewGuid();
        string json = $$$"""{"requestId":"remove-missing","payload":{"$type":"helloDevice","guid":"{{{unknownGuid}}}"}}""";

        // Act
        HttpResponseMessage response = //Used in assert
            await PostJsonAsync("/api/devices/remove", json);

        // Assert
        Assert.AreEqual(HttpStatusCode.NotFound, response.StatusCode);
    }

    /// <summary>
    /// Removing a device with a null payload should return 400.
    /// </summary>
    [TestMethod]
    public async Task Remove_NullPayload_ReturnsBadRequest()
    {
        // Arrange
        string json = """{"requestId":"remove-null","payload":null}""";

        // Act
        HttpResponseMessage response = //Used in assert
            await PostJsonAsync("/api/devices/remove", json);

        // Assert
        Assert.AreEqual(HttpStatusCode.BadRequest, response.StatusCode);
    }

    /// <summary>
    /// Requesting a snapshot where no devices exist should return an empty
    /// snapshot at version 0.
    /// </summary>
    [TestMethod]
    public async Task Get_WithNoDevices_ReturnsEmptySnapshot()
    {
        // Arrange
        const int expectedVersion = 0;
        const int initialSince = 0;

        // Act
        HttpResponseMessage response = //Used in assert
            await Client.GetAsync($"/api/devices?since={initialSince}");

        // Assert
        Assert.AreEqual(HttpStatusCode.OK, response.StatusCode);
        DeviceSnapshotDto snapshot = //Used in assert
            (await response.Content.ReadFromJsonAsync<DeviceSnapshotDto>(JsonOptions))!;
        Assert.AreEqual(expectedVersion, snapshot.Version);
        Assert.IsEmpty(snapshot.Devices);
    }

    /// <summary>
    /// Requesting a snapshot where the client is behind should return the
    /// current version and devices.
    /// </summary>
    [TestMethod]
    public async Task Get_WhenClientIsBehind_ReturnsCurrentSnapshot()
    {
        // Arrange
        const int expectedVersion = 2;
        const int expectedDeviceCount = 2;
        const int behindSince = 1;
        await CreateTwoHelloDevicesAsync();

        // Act
        HttpResponseMessage response = //Used in assert
            await Client.GetAsync($"/api/devices?since={behindSince}");

        // Assert
        Assert.AreEqual(HttpStatusCode.OK, response.StatusCode);
        DeviceSnapshotDto snapshot = //Used in assert
            (await response.Content.ReadFromJsonAsync<DeviceSnapshotDto>(JsonOptions))!;
        Assert.AreEqual(expectedVersion, snapshot.Version);
        Assert.HasCount(expectedDeviceCount, snapshot.Devices);
    }

    /// <summary>
    /// Requesting a snapshot where since matches or exceeds the current
    /// version should return 304 Not Modified.
    /// </summary>
    /// <param name="since">The version the client claims to already have.</param>
    [TestMethod]
    [DataRow(2)]
    [DataRow(3)]
    public async Task Get_WhenClientIsUpToDate_ReturnsNotModified(int since)
    {
        // Arrange
        await CreateTwoHelloDevicesAsync();

        // Act
        HttpResponseMessage response = //Used in assert
            await Client.GetAsync($"/api/devices?since={since}");

        // Assert
        Assert.AreEqual(HttpStatusCode.NotModified, response.StatusCode);
    }

    /// <summary>
    /// Creates two HelloDevices so snapshot tests start at version 2.
    /// Used by Get_WhenClientIsBehind_ReturnsCurrentSnapshot() and
    /// Get_WhenClientIsUpToDate_ReturnsNotModified().
    /// </summary>
    private async Task CreateTwoHelloDevicesAsync()
    {
        await CreateHelloDeviceAsync(requestId: "version-1");
        await CreateHelloDeviceAsync(requestId: "version-2");
    }

    /// <summary>
    /// Reads the GUID out of a create-device response body.
    /// Used by Create_HelloDevice_ReturnsTheDeviceAndSnapshotEntry().
    /// </summary>
    /// <param name="body">The parsed create-device response body.</param>
    /// <returns>The GUID of the newly created device.</returns>
    private static Guid guid(JsonElement body) =>
        body.GetProperty("data").GetProperty("guid").GetGuid();
}
