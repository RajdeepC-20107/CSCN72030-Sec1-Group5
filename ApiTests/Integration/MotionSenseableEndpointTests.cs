using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using ApiTests.Support;
using SCADAHMI_API.Contracts.DTOs;
using SCADAHMI_Project;

namespace ApiTests.Integration;

/// <summary>
/// Test class for /api/motionsenseable endpoints. Covers create/remove/get,
/// observe/stop-observing assignment, and the shared-version/additive snapshot contract.
/// </summary>
[TestCategory("Integration")]
[TestClass]
public sealed class MotionSenseableEndpointTests : ApiTestBase
{
    [TestMethod]
    public async Task Create_Seat_ReturnsSeatAndAppearsInGet()
    {
        // Arrange
        string json = """
            {
              "requestId": "create-seat",
              "payload": {
                "$type": "seat",
                "position": { "x": 1, "y": 2, "z": 3 }
              }
            }
            """;

        // Act
        HttpResponseMessage response = await PostJsonAsync("/api/motionsenseable/create", json);
        JsonElement body = await ReadJsonAsync(response);
        HttpResponseMessage getResponse = await Client.GetAsync("/api/motionsenseable");
        JsonElement list = await ReadJsonAsync(getResponse);

        // Assert
        Assert.AreEqual(HttpStatusCode.OK, response.StatusCode);
        Assert.IsTrue(body.GetProperty("success").GetBoolean());
        JsonElement data = body.GetProperty("data");
        Assert.AreEqual("seat", data.GetProperty("$type").GetString());
        Assert.AreEqual(1, data.GetProperty("position").GetProperty("x").GetDouble());
        Assert.AreEqual(2, data.GetProperty("position").GetProperty("y").GetDouble());
        Assert.AreEqual(3, data.GetProperty("position").GetProperty("z").GetDouble());
        Assert.IsFalse(data.GetProperty("seatedOn").GetBoolean());

        Assert.AreEqual(HttpStatusCode.OK, getResponse.StatusCode);
        Assert.AreEqual(JsonValueKind.Array, list.ValueKind);
        Assert.AreEqual(1, list.GetArrayLength());
        Assert.AreEqual(data.GetProperty("guid").GetGuid(), list[0].GetProperty("guid").GetGuid());
    }

    [TestMethod]
    public async Task Create_EntranceDoor_ReturnsDoor()
    {
        // Arrange
        string json = """
            {
              "requestId": "create-door",
              "payload": { "$type": "entranceDoor", "opened": true }
            }
            """;

        // Act
        HttpResponseMessage response = await PostJsonAsync("/api/motionsenseable/create", json);
        JsonElement body = await ReadJsonAsync(response);

        // Assert
        Assert.AreEqual(HttpStatusCode.OK, response.StatusCode);
        JsonElement data = body.GetProperty("data");
        Assert.AreEqual("entranceDoor", data.GetProperty("$type").GetString());
        Assert.IsTrue(data.GetProperty("opened").GetBoolean());
        Assert.AreEqual(1, data.GetProperty("changeCount").GetInt64());
    }

    [TestMethod]
    public async Task Create_UnsupportedPayload_ReturnsBadRequest()
    {
        // Arrange
        string json = """{"requestId":"bad","payload":{"$type":"unknown"}}""";

        // Act
        HttpResponseMessage response = await PostJsonAsync("/api/motionsenseable/create", json);

        // Assert
        Assert.AreEqual(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [TestMethod]
    public async Task Create_NullPayload_ReturnsBadRequest()
    {
        // Arrange
        string json = """{"requestId":"bad","payload":null}""";

        // Act
        HttpResponseMessage response = await PostJsonAsync("/api/motionsenseable/create", json);

        // Assert
        Assert.AreEqual(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [TestMethod]
    public async Task Remove_Seat_RemovesIt()
    {
        // Arrange
        Guid seatGuid = await CreateSeatAsync("remove-seat-create");

        string json = $$"""
            {
              "requestId": "remove-seat",
              "payload": { "$type": "seat", "guid": "{{seatGuid}}" }
            }
            """;

        // Act
        HttpResponseMessage response = await PostJsonAsync("/api/motionsenseable/remove", json);
        JsonElement list = await ReadJsonAsync(await Client.GetAsync("/api/motionsenseable"));

        // Assert
        Assert.AreEqual(HttpStatusCode.OK, response.StatusCode);
        Assert.IsTrue((await ReadJsonAsync(response)).GetProperty("success").GetBoolean());
        Assert.AreEqual(0, list.GetArrayLength());
    }

    [TestMethod]
    public async Task Remove_UnknownGuid_ReturnsNotFound()
    {
        // Arrange
        Guid missing = Guid.NewGuid();
        string json = $$"""
            {
              "requestId": "remove-missing",
              "payload": { "$type": "seat", "guid": "{{missing}}" }
            }
            """;

        // Act
        HttpResponseMessage response = await PostJsonAsync("/api/motionsenseable/remove", json);

        // Assert
        Assert.AreEqual(HttpStatusCode.NotFound, response.StatusCode);
    }

    [TestMethod]
    public async Task Remove_NullPayload_ReturnsBadRequest()
    {
        // Act
        HttpResponseMessage response = await PostJsonAsync(
            "/api/motionsenseable/remove",
            """{"requestId":"remove-null","payload":null}""");

        // Assert
        Assert.AreEqual(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [TestMethod]
    public async Task Get_WithNoMotionSenseables_ReturnsEmptyArray()
    {
        // Act
        HttpResponseMessage response = await Client.GetAsync("/api/motionsenseable");
        JsonElement list = await ReadJsonAsync(response);

        // Assert
        Assert.AreEqual(HttpStatusCode.OK, response.StatusCode);
        Assert.AreEqual(JsonValueKind.Array, list.ValueKind);
        Assert.AreEqual(0, list.GetArrayLength());
    }

    [TestMethod]
    public async Task Observe_AssignsSeatToMotionSensor_BumpsVersionAndUpdatesSnapshot()
    {
        // Arrange
        Guid sensorGuid = await CreateMotionSensorAsync("observe-sensor");
        Guid seatGuid = await CreateSeatAsync("observe-seat");
        int versionBefore = (await GetSnapshotAsync()).Version;

        string json = $$"""
            {
              "requestId": "observe",
              "sensorGuid": "{{sensorGuid}}",
              "senseableGuid": "{{seatGuid}}"
            }
            """;

        // Act
        HttpResponseMessage response = await PostJsonAsync("/api/motionsenseable/observe", json);
        DeviceSnapshotDto snapshot = await GetSnapshotAsync();

        // Assert
        Assert.AreEqual(HttpStatusCode.OK, response.StatusCode);
        Assert.IsTrue((await ReadJsonAsync(response)).GetProperty("success").GetBoolean());
        Assert.AreEqual(versionBefore + 1, snapshot.Version);

        MotionSensorStateDto sensor = (MotionSensorStateDto)snapshot.Devices.Single(d => d.Guid == sensorGuid);
        CollectionAssert.Contains(sensor.ObservedSenseables.ToList(), seatGuid);
    }

    [TestMethod]
    public async Task StopObserving_RemovesAssignment_BumpsVersion()
    {
        // Arrange
        Guid sensorGuid = await CreateMotionSensorAsync("unobserve-sensor");
        Guid seatGuid = await CreateSeatAsync("unobserve-seat");
        await PostJsonAsync("/api/motionsenseable/observe", $$"""
            {"requestId":"observe","sensorGuid":"{{sensorGuid}}","senseableGuid":"{{seatGuid}}"}
            """);
        int versionBefore = (await GetSnapshotAsync()).Version;

        // Act
        HttpResponseMessage response = await PostJsonAsync("/api/motionsenseable/stop-observing", $$"""
            {"requestId":"stop","sensorGuid":"{{sensorGuid}}","senseableGuid":"{{seatGuid}}"}
            """);
        DeviceSnapshotDto snapshot = await GetSnapshotAsync();

        // Assert
        Assert.AreEqual(HttpStatusCode.OK, response.StatusCode);
        Assert.AreEqual(versionBefore + 1, snapshot.Version);
        MotionSensorStateDto sensor = (MotionSensorStateDto)snapshot.Devices.Single(d => d.Guid == sensorGuid);
        CollectionAssert.DoesNotContain(sensor.ObservedSenseables.ToList(), seatGuid);
    }

    [TestMethod]
    public async Task Observe_UnknownSensor_ReturnsNotFound()
    {
        Guid seatGuid = await CreateSeatAsync("observe-missing-sensor-seat");
        HttpResponseMessage response = await PostJsonAsync("/api/motionsenseable/observe", $$"""
            {"requestId":"observe","sensorGuid":"{{Guid.NewGuid()}}","senseableGuid":"{{seatGuid}}"}
            """);

        Assert.AreEqual(HttpStatusCode.NotFound, response.StatusCode);
    }

    [TestMethod]
    public async Task Observe_MissingSenseable_ReturnsBadRequest()
    {
        Guid sensorGuid = await CreateMotionSensorAsync("observe-missing-senseable-sensor");
        HttpResponseMessage response = await PostJsonAsync("/api/motionsenseable/observe", $$"""
            {"requestId":"observe","sensorGuid":"{{sensorGuid}}","senseableGuid":"{{Guid.NewGuid()}}"}
            """);

        Assert.AreEqual(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [TestMethod]
    public async Task StopObserving_MissingAssignment_ReturnsBadRequest()
    {
        Guid sensorGuid = await CreateMotionSensorAsync("unobserve-missing-sensor");
        Guid seatGuid = await CreateSeatAsync("unobserve-missing-seat");
        HttpResponseMessage response = await PostJsonAsync("/api/motionsenseable/stop-observing", $$"""
            {"requestId":"stop","sensorGuid":"{{sensorGuid}}","senseableGuid":"{{seatGuid}}"}
            """);

        Assert.AreEqual(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [TestMethod]
    public async Task Snapshot_IncludesMotionSenseablesAndSharesVersionAcrossRegistries()
    {
        // Arrange
        Guid deviceGuid = await CreateHelloDeviceAsync("shared-version-device");
        DeviceSnapshotDto afterDevice = await GetSnapshotAsync();
        Guid seatGuid = await CreateSeatAsync("shared-version-seat");

        // Act
        HttpResponseMessage behindResponse = await Client.GetAsync($"/api/devices?since={afterDevice.Version}");
        DeviceSnapshotDto? snapshot = await behindResponse.Content.ReadFromJsonAsync<DeviceSnapshotDto>(JsonOptions);
        HttpResponseMessage currentResponse = await Client.GetAsync($"/api/devices?since={snapshot!.Version}");

        // Assert
        Assert.AreEqual(afterDevice.Version + 1, snapshot.Version);
        Assert.IsTrue(snapshot.Devices.Any(d => d.Guid == deviceGuid));
        Assert.IsTrue(snapshot.MotionSenseables.Any(s => s.Guid == seatGuid));
        Assert.AreEqual(HttpStatusCode.NotModified, currentResponse.StatusCode);
    }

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

    private async Task<Guid> CreateEntranceDoorAsync(string requestId, bool opened = false)
    {
        HttpResponseMessage response = await PostJsonAsync("/api/motionsenseable/create", $$"""
            {
              "requestId": {{JsonSerializer.Serialize(requestId)}},
              "payload": { "$type": "entranceDoor", "opened": {{(opened ? "true" : "false")}} }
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
