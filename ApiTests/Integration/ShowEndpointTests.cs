using System.Net;
using System.Text.Json;
using ApiTests.Support;
using Microsoft.EntityFrameworkCore;
using SCADAHMI_API.Contracts.DTOs;
using SCADAHMI_Project;

namespace ApiTests.Integration;

/// <summary>
/// Test class for the /api/show endpoints. Covers the current show state,
/// starting and ending the show, the automatic light changes, idempotent
/// start/end calls, and the fact that the GET request is not logged.
/// </summary>
[TestCategory("Integration")]
[TestClass]
public sealed class ShowEndpointTests : ApiTestBase
{
    /// <summary>
    /// Requesting the show state while stopped should return 200 with
    /// playing false, and GET requests should not be logged.
    /// </summary>
    [TestMethod]
    public async Task Get_WhenTheShowIsStopped_ReturnsNotPlaying()
    {
        // Act
        HttpResponseMessage response = //Used in assert
            await Client.GetAsync("/api/show");
        JsonElement body = await ReadJsonAsync(response); //Used in assert
        int eventCount = await WithDbAsync(db => db.ApiEvents.CountAsync()); //Used in assert

        // Assert
        // The response is the bare show state, matching GET /api/devices.
        Assert.AreEqual(HttpStatusCode.OK, response.StatusCode);
        Assert.IsFalse(body.GetProperty("playing").GetBoolean());

        // Snapshot GETs are not logged, so /api/show GET is not either.
        Assert.AreEqual(0, eventCount);
    }

    /// <summary>
    /// Starting the show should dim the lights to the automatic dim level and
    /// return playing true.
    /// </summary>
    [TestMethod]
    public async Task Start_DimsTheLightsAndReturnsPlaying()
    {
        // Arrange
        const string requestId = "show-start";
        Guid deviceGuid = await CreateLightsDeviceAsync("show-start-create"); //Used in assert
        string json = $$$"""{"requestId":"{{{requestId}}}"}""";

        // Act
        HttpResponseMessage response = //Used in assert
            await PostJsonAsync("/api/show/start", json);
        JsonElement body = await ReadJsonAsync(response); //Used in assert
        DeviceSnapshotDto snapshot = await GetSnapshotAsync(); //Used in assert

        // Assert
        // The response wraps the new show state.
        Assert.AreEqual(HttpStatusCode.OK, response.StatusCode);
        Assert.IsTrue(body.GetProperty("success").GetBoolean());
        Assert.IsTrue(body.GetProperty("data").GetProperty("playing").GetBoolean());

        // The light was dimmed to the automatic level.
        LightsStateDto lights = //Used in assert
            (LightsStateDto)snapshot.Devices.Single(entry => entry.Guid == deviceGuid);
        Assert.AreEqual(LightingAutomation.DIM_LEVEL, lights.TargetBrightness);
        Assert.IsTrue(lights.IsDimmed);
    }

    /// <summary>
    /// Starting the show with an empty body should still work, so existing
    /// clients that post no request envelope keep working.
    /// </summary>
    [TestMethod]
    public async Task Start_WithoutARequestBody_StartsTheShow()
    {
        // Act
        HttpResponseMessage response = //Used in assert
            await Client.PostAsync("/api/show/start", content: null);
        JsonElement body = await ReadJsonAsync(response); //Used in assert

        // Assert
        Assert.AreEqual(HttpStatusCode.OK, response.StatusCode);
        Assert.IsTrue(body.GetProperty("data").GetProperty("playing").GetBoolean());
    }

    /// <summary>
    /// Starting an already-playing show should return 200 without changing
    /// the registry version again.
    /// </summary>
    [TestMethod]
    public async Task Start_WhenAlreadyPlaying_ReturnsOkWithoutChangingTheVersion()
    {
        // Arrange
        string json = """{"requestId":"show-start-twice"}""";
        await PostJsonAsync("/api/show/start", json);
        int versionBefore = (await GetSnapshotAsync()).Version; //Used in assert

        // Act
        HttpResponseMessage response = //Used in assert
            await PostJsonAsync("/api/show/start", json);
        JsonElement body = await ReadJsonAsync(response); //Used in assert

        // Assert
        Assert.AreEqual(HttpStatusCode.OK, response.StatusCode);
        Assert.IsTrue(body.GetProperty("data").GetProperty("playing").GetBoolean());
        Assert.AreEqual(versionBefore, (await GetSnapshotAsync()).Version);
    }

    /// <summary>
    /// Ending a playing show should restore each light and return playing
    /// false.
    /// </summary>
    [TestMethod]
    public async Task End_RestoresTheLightsAndReturnsStopped()
    {
        // Arrange
        const double expectedBrightness = 100;
        Guid deviceGuid = await CreateLightsDeviceAsync("show-end-create"); //Used in assert
        int versionBeforeStart = (await GetSnapshotAsync()).Version; //Used in assert
        await PostJsonAsync("/api/show/start", """{"requestId":"show-end-start"}""");

        // Act
        HttpResponseMessage response = //Used in assert
            await PostJsonAsync("/api/show/end", """{"requestId":"show-end"}""");
        JsonElement body = await ReadJsonAsync(response); //Used in assert
        DeviceSnapshotDto snapshot = await GetSnapshotAsync(); //Used in assert

        // Assert
        // The response reports that the show stopped.
        Assert.AreEqual(HttpStatusCode.OK, response.StatusCode);
        Assert.IsFalse(body.GetProperty("data").GetProperty("playing").GetBoolean());

        // The light is back at its pre-show level and the start/end commands
        // both bumped the version.
        LightsStateDto lights = //Used in assert
            (LightsStateDto)snapshot.Devices.Single(entry => entry.Guid == deviceGuid);
        Assert.AreEqual(expectedBrightness, lights.TargetBrightness);
        Assert.IsFalse(lights.IsDimmed);
        Assert.AreEqual(versionBeforeStart + 2, snapshot.Version);
    }

    /// <summary>
    /// Ending a stopped show should return 200 without changing the version.
    /// </summary>
    [TestMethod]
    public async Task End_WhenNotPlaying_ReturnsOkWithoutChangingTheVersion()
    {
        // Arrange
        int versionBefore = (await GetSnapshotAsync()).Version; //Used in assert

        // Act
        HttpResponseMessage response = //Used in assert
            await PostJsonAsync("/api/show/end", """{"requestId":"show-end-stopped"}""");
        JsonElement body = await ReadJsonAsync(response); //Used in assert

        // Assert
        Assert.AreEqual(HttpStatusCode.OK, response.StatusCode);
        Assert.IsFalse(body.GetProperty("data").GetProperty("playing").GetBoolean());
        Assert.AreEqual(versionBefore, (await GetSnapshotAsync()).Version);
    }

    /// <summary>
    /// Ending the show a second time should keep it stopped without changing
    /// the version again.
    /// </summary>
    [TestMethod]
    public async Task EndTwice_KeepsTheShowStopped()
    {
        // Arrange
        const double expectedBrightness = 100;
        Guid deviceGuid = await CreateLightsDeviceAsync("show-end-twice-create"); //Used in assert
        await PostJsonAsync("/api/show/start", """{"requestId":"show-end-twice-start"}""");
        await PostJsonAsync("/api/show/end", """{"requestId":"show-end-twice-first"}""");
        int versionBefore = (await GetSnapshotAsync()).Version; //Used in assert

        // Act
        HttpResponseMessage response = //Used in assert
            await PostJsonAsync("/api/show/end", """{"requestId":"show-end-twice-second"}""");
        JsonElement body = await ReadJsonAsync(response); //Used in assert
        DeviceSnapshotDto snapshot = await GetSnapshotAsync(); //Used in assert

        // Assert
        Assert.AreEqual(HttpStatusCode.OK, response.StatusCode);
        Assert.IsFalse(body.GetProperty("data").GetProperty("playing").GetBoolean());
        Assert.AreEqual(versionBefore, snapshot.Version);
        LightsStateDto lights = //Used in assert
            (LightsStateDto)snapshot.Devices.Single(entry => entry.Guid == deviceGuid);
        Assert.AreEqual(expectedBrightness, lights.TargetBrightness);
        Assert.IsFalse(lights.IsDimmed);
    }
}
