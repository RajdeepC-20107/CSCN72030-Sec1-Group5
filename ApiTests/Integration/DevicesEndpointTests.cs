using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using ApiTests.Support;
using SCADAHMI_API.Contracts.DTOs;

namespace ApiTests.Integration;

/// <summary>
/// Test class for the /api/devices endpoints. Covers creating both device
/// types, the discriminator and null-payload rejections, removing devices,
/// and the since-based snapshot response.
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
