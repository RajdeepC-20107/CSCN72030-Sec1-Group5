using System.Net;
using System.Text.Json;
using ApiTests.Support;
using Microsoft.EntityFrameworkCore;
using SCADAHMI_API.Data;

namespace ApiTests.Integration;

/// <summary>
/// Test class for SQLite event logging. Covers which requests and commands
/// produce ApiEvent and CommandEvent rows, which ones are rejected before
/// logging, and the JSON shape stored in those rows. The worker writes in the
/// background, so Act waits for rows to appear before Assert reads them.
/// </summary>
[TestCategory("Integration")]
[TestClass]
public sealed class EventLoggingTests : ApiTestBase
{
    /// <summary>
    /// Creating a device should log one ApiEvent with the request and response
    /// JSON and no CommandEvent.
    /// </summary>
    [TestMethod]
    public async Task CreateDevice_LogsTheApiEventAndNoCommand()
    {
        // Arrange
        const string expectedRequestId = "log-create";
        const string expectedMessage = "logged";
        const int expectedStatusCode = 200;
        const int expectedVersion = 1;
        const int expectedEventCount = 1;
        DateTimeOffset before = DateTimeOffset.UtcNow; //Used in assert

        // Act
        Guid deviceGuid = //Used in assert
            await CreateHelloDeviceAsync(expectedRequestId, expectedMessage);
        List<ApiEvent> events = await EventuallyAsync( //Used in assert
            () => WithDbAsync(db => db.ApiEvents.AsNoTracking().ToListAsync()),
            rows => rows.Count == expectedEventCount);

        // Assert
        // The logged request has the create request's identity, status, and version.
        ApiEvent apiEvent = events.Single(); //Used in assert
        Assert.AreEqual(expectedRequestId, apiEvent.RequestId);
        Assert.AreEqual("CreateDeviceRequest", apiEvent.RequestType);
        Assert.AreEqual(expectedStatusCode, apiEvent.StatusCode);
        Assert.IsTrue(apiEvent.Success);
        Assert.IsNull(apiEvent.Error);
        Assert.AreEqual(expectedVersion, apiEvent.Version);

        // The timestamp is UTC and falls within the test's execution window.
        Assert.IsTrue(apiEvent.OccurredAt >= before.AddSeconds(-1));
        Assert.IsTrue(apiEvent.OccurredAt <= DateTimeOffset.UtcNow.AddSeconds(1));
        Assert.AreEqual(TimeSpan.Zero, apiEvent.OccurredAt.Offset);

        // The stored request JSON keeps the discriminator and message.
        using JsonDocument request = JsonDocument.Parse(apiEvent.RequestJson);
        Assert.AreEqual("helloDevice",
            request.RootElement.GetProperty("payload").GetProperty("$type").GetString());
        Assert.AreEqual(expectedMessage,
            request.RootElement.GetProperty("payload").GetProperty("message").GetString());

        // The stored response JSON carries the created device's GUID.
        using JsonDocument response = JsonDocument.Parse(apiEvent.ResponseJson!);
        Assert.AreEqual(deviceGuid,
            response.RootElement.GetProperty("data").GetProperty("guid").GetGuid());

        // A create request produces no command event.
        Assert.AreEqual(0, await WithDbAsync(db => db.CommandEvents.CountAsync()));
    }

    /// <summary>
    /// Renaming a device where the command carries a GUID-keyed map should log
    /// that command with its GUID arguments and also log the rename request.
    /// </summary>
    [TestMethod]
    public async Task RenameDevice_LogsTheCommandWithGuidArguments()
    {
        // Arrange
        const string expectedRequestId = "log-rename";
        const string expectedName = "Renamed";
        const int expectedStatusCode = 200;
        const int expectedVersion = 2;
        Guid deviceGuid = await CreateHelloDeviceAsync("log-rename-create"); //Used in assert
        await EventuallyAsync(
            () => WithDbAsync(db => db.ApiEvents.CountAsync()),
            count => count == 1);
        string json = $$$"""
            {
              "requestId": "{{{expectedRequestId}}}",
              "payload": { "deviceNames": { "{{{deviceGuid}}}": "{{{expectedName}}}" } }
            }
            """;

        // Act
        HttpResponseMessage response = //Used in assert
            await PostJsonAsync("/api/commands/rename-device", json);
        List<CommandEvent> commands = await EventuallyAsync( //Used in assert
            () => WithDbAsync(db => db.CommandEvents.AsNoTracking().ToListAsync()),
            rows => rows.Count == 1);
        List<ApiEvent> apiEvents = await EventuallyAsync( //Used in assert
            () => WithDbAsync(db => db.ApiEvents.AsNoTracking().ToListAsync()),
            rows => rows.Count == 2);

        // Assert
        // The rename command was accepted.
        Assert.AreEqual(HttpStatusCode.OK, response.StatusCode);

        // The command row records the rename with its GUID key and version.
        CommandEvent command = commands.Single(); //Used in assert
        Assert.AreEqual("RenameDeviceCommand", command.CommandType);
        Assert.IsTrue(command.VersionChanged);
        Assert.AreEqual(expectedVersion, command.Version);
        StringAssert.Contains(command.ArgsJson, deviceGuid.ToString());
        StringAssert.Contains(command.ArgsJson, expectedName);

        // The matching API event records the rename request.
        ApiEvent rename = apiEvents.Single(row => row.RequestId == expectedRequestId); //Used in assert
        Assert.AreEqual("RenameDeviceRequest", rename.RequestType);
        Assert.AreEqual(expectedStatusCode, rename.StatusCode);
        Assert.IsTrue(rename.Success);
        Assert.AreEqual(expectedVersion, rename.Version);
    }

    /// <summary>
    /// Posting a set-message command with an empty messages map should log a
    /// failed ApiEvent and no CommandEvent.
    /// </summary>
    [TestMethod]
    public async Task RejectedCommand_LogsTheFailedApiEventWithoutACommandEvent()
    {
        // Arrange
        const string expectedRequestId = "log-noop";
        const int expectedStatusCode = 400;
        await CreateHelloDeviceAsync("log-noop-create", "same message");
        await EventuallyAsync(
            () => WithDbAsync(db => db.ApiEvents.CountAsync()),
            count => count == 1);
        string json = $$$"""
            {
              "requestId": "{{{expectedRequestId}}}",
              "payload": { "messages": {} }
            }
            """;

        // Act
        HttpResponseMessage response = //Used in assert
            await PostJsonAsync("/api/commands/set-message", json);
        List<ApiEvent> events = await EventuallyAsync( //Used in assert
            () => WithDbAsync(db => db.ApiEvents.AsNoTracking().ToListAsync()),
            rows => rows.Count == 2);

        // Assert
        // The empty messages map was rejected.
        Assert.AreEqual(HttpStatusCode.BadRequest, response.StatusCode);

        // The rejected request was logged as a failed API event with an error.
        ApiEvent failed = events.Single(row => row.RequestId == expectedRequestId); //Used in assert
        Assert.AreEqual(expectedStatusCode, failed.StatusCode);
        Assert.IsFalse(failed.Success);
        Assert.IsNotNull(failed.Error);

        // Dispatch rejected the request, so no command event was logged.
        Assert.AreEqual(0, await WithDbAsync(db => db.CommandEvents.CountAsync()));
    }

    /// <summary>
    /// Posting a set-lights-rgb command where the values are unchanged should
    /// log a CommandEvent with VersionChanged false.
    /// </summary>
    [TestMethod]
    public async Task NoOpRgbCommand_IsLoggedWithVersionChangedFalse()
    {
        // Arrange
        const byte currentRed = 1;
        const byte currentGreen = 2;
        const byte currentBlue = 3;
        const int expectedVersion = 1;
        Guid deviceGuid = await CreateLightsDeviceAsync(
            "log-rgb-create",
            red: currentRed,
            green: currentGreen,
            blue: currentBlue);
        await EventuallyAsync(
            () => WithDbAsync(db => db.ApiEvents.CountAsync()),
            count => count == 1);
        string json = $$$"""
            {
              "requestId": "log-rgb-noop",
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
        List<CommandEvent> commands = await EventuallyAsync( //Used in assert
            () => WithDbAsync(db => db.CommandEvents.AsNoTracking().ToListAsync()),
            rows => rows.Count == 1);

        // Assert
        // The no-op command was accepted.
        Assert.AreEqual(HttpStatusCode.OK, response.StatusCode);

        // The command row records the no-op without bumping the version.
        CommandEvent command = commands.Single(); //Used in assert
        Assert.AreEqual("SetLightsRGBCommand", command.CommandType);
        Assert.IsFalse(command.VersionChanged);
        Assert.AreEqual(expectedVersion, command.Version);
    }

    /// <summary>
    /// Requesting snapshots before and after a create should leave the event
    /// tables with only the create request's row.
    /// </summary>
    [TestMethod]
    public async Task GetRequests_AreNotLogged()
    {
        // Arrange
        const int initialSince = 0;
        const int currentSince = 1;
        const int expectedEventCount = 1;

        // Act
        await Client.GetAsync($"/api/devices?since={initialSince}");
        await CreateHelloDeviceAsync("log-get-create");
        await EventuallyAsync(
            () => WithDbAsync(db => db.ApiEvents.CountAsync()),
            count => count == expectedEventCount);
        HttpResponseMessage notModified = //Used in assert
            await Client.GetAsync($"/api/devices?since={currentSince}");

        // Assert
        // A client already at the current version gets a 304 response.
        Assert.AreEqual(HttpStatusCode.NotModified, notModified.StatusCode);

        // Neither snapshot request added an API event.
        Assert.AreEqual(expectedEventCount,
            await WithDbAsync(db => db.ApiEvents.CountAsync()));
    }

    /// <summary>
    /// Posting malformed JSON should return 400 and write nothing to either
    /// event table.
    /// </summary>
    [TestMethod]
    public async Task MalformedJson_IsRejectedBeforeLogging()
    {
        // Arrange
        string json = """{"requestId":"broken","payload":""";

        // Act
        HttpResponseMessage response = //Used in assert
            await PostJsonAsync("/api/devices/create", json);

        // Assert
        Assert.AreEqual(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.AreEqual(0, await WithDbAsync(db => db.ApiEvents.CountAsync()));
        Assert.AreEqual(0, await WithDbAsync(db => db.CommandEvents.CountAsync()));
    }

    /// <summary>
    /// Posting an unknown discriminator should return 400 and write nothing
    /// to the API event table.
    /// </summary>
    [TestMethod]
    public async Task UnknownDiscriminator_IsRejectedBeforeLogging()
    {
        // Arrange
        string json = """{"requestId":"log-unknown","payload":{"$type":"unknown"}}""";

        // Act
        HttpResponseMessage response = //Used in assert
            await PostJsonAsync("/api/devices/create", json);

        // Assert
        Assert.AreEqual(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.AreEqual(0, await WithDbAsync(db => db.ApiEvents.CountAsync()));
    }

    /// <summary>
    /// Logging a print-messages request should write camelCase JSON keys and
    /// omit null response members.
    /// </summary>
    [TestMethod]
    public async Task LogJson_IsCamelCaseAndOmitsNulls()
    {
        // Arrange
        string json = """{"requestId":"log-print"}""";

        // Act
        HttpResponseMessage response = //Used in assert
            await PostJsonAsync("/api/commands/print-messages", json);
        List<ApiEvent> events = await EventuallyAsync( //Used in assert
            () => WithDbAsync(db => db.ApiEvents.AsNoTracking().ToListAsync()),
            rows => rows.Count == 1);

        // Assert
        // The print-messages request was accepted.
        Assert.AreEqual(HttpStatusCode.OK, response.StatusCode);

        // The logged request JSON uses camelCase keys.
        ApiEvent apiEvent = events.Single(); //Used in assert
        using JsonDocument request = JsonDocument.Parse(apiEvent.RequestJson);
        Assert.IsTrue(request.RootElement.TryGetProperty("requestId", out _));
        Assert.IsFalse(request.RootElement.TryGetProperty("RequestId", out _));

        // The logged response JSON omits null data and error members.
        using JsonDocument responseJson = JsonDocument.Parse(apiEvent.ResponseJson!);
        Assert.IsTrue(responseJson.RootElement.TryGetProperty("success", out _));
        Assert.IsFalse(responseJson.RootElement.TryGetProperty("data", out _));
        Assert.IsFalse(responseJson.RootElement.TryGetProperty("error", out _));
    }

    /// <summary>
    /// Starting the show should log a StartShowRequest API event and the
    /// SetLightsBrightnessCommand it publishes.
    /// </summary>
    [TestMethod]
    public async Task StartShow_LogsTheApiEventAndTheDimCommand()
    {
        // Arrange
        const string expectedRequestId = "log-show-start";
        const int expectedStatusCode = 200;
        const int expectedVersion = 2;
        Guid deviceGuid = await CreateLightsDeviceAsync("log-show-create"); //Used in assert
        await EventuallyAsync(
            () => WithDbAsync(db => db.ApiEvents.CountAsync()),
            count => count == 1);
        string json = $$$"""{"requestId":"{{{expectedRequestId}}}"}""";

        // Act
        HttpResponseMessage response = //Used in assert
            await PostJsonAsync("/api/show/start", json);
        List<ApiEvent> events = await EventuallyAsync( //Used in assert
            () => WithDbAsync(db => db.ApiEvents.AsNoTracking().ToListAsync()),
            rows => rows.Count == 2);
        List<CommandEvent> commands = await EventuallyAsync( //Used in assert
            () => WithDbAsync(db => db.CommandEvents.AsNoTracking().ToListAsync()),
            rows => rows.Count == 1);

        // Assert
        // The show start was accepted.
        Assert.AreEqual(HttpStatusCode.OK, response.StatusCode);

        // The API event records the show request and its response.
        ApiEvent start = events.Single(row => row.RequestId == expectedRequestId); //Used in assert
        Assert.AreEqual("StartShowRequest", start.RequestType);
        Assert.AreEqual(expectedStatusCode, start.StatusCode);
        Assert.IsTrue(start.Success);
        Assert.IsNull(start.Error);
        Assert.AreEqual(expectedVersion, start.Version);
        using JsonDocument responseJson = JsonDocument.Parse(start.ResponseJson!);
        Assert.IsTrue(responseJson.RootElement
            .GetProperty("data").GetProperty("playing").GetBoolean());

        // The dim command was logged with the light it changed.
        CommandEvent command = commands.Single(); //Used in assert
        Assert.AreEqual("SetLightsBrightnessCommand", command.CommandType);
        Assert.IsTrue(command.VersionChanged);
        Assert.AreEqual(expectedVersion, command.Version);
        StringAssert.Contains(command.ArgsJson, deviceGuid.ToString());
    }

    /// <summary>
    /// Ending the show should log an EndShowRequest API event and the
    /// SetLightsBrightnessCommand that restores the lights.
    /// </summary>
    [TestMethod]
    public async Task EndShow_LogsTheApiEventAndTheRestoreCommand()
    {
        // Arrange
        const string expectedRequestId = "log-show-end";
        const int expectedStatusCode = 200;
        const int expectedVersion = 3;
        await CreateLightsDeviceAsync("log-show-end-create");
        await EventuallyAsync(
            () => WithDbAsync(db => db.ApiEvents.CountAsync()),
            count => count == 1);
        await PostJsonAsync("/api/show/start", """{"requestId":"log-show-start"}""");
        await EventuallyAsync(
            () => WithDbAsync(db => db.ApiEvents.CountAsync()),
            count => count == 2);
        await EventuallyAsync(
            () => WithDbAsync(db => db.CommandEvents.CountAsync()),
            count => count == 1);
        string json = $$$"""{"requestId":"{{{expectedRequestId}}}"}""";

        // Act
        HttpResponseMessage response = //Used in assert
            await PostJsonAsync("/api/show/end", json);
        List<ApiEvent> events = await EventuallyAsync( //Used in assert
            () => WithDbAsync(db => db.ApiEvents.AsNoTracking().ToListAsync()),
            rows => rows.Count == 3);
        List<CommandEvent> commands = await EventuallyAsync( //Used in assert
            () => WithDbAsync(db => db.CommandEvents.AsNoTracking().ToListAsync()),
            rows => rows.Count == 2);

        // Assert
        // The show end was accepted.
        Assert.AreEqual(HttpStatusCode.OK, response.StatusCode);

        // The API event records the end request and the stopped show state.
        ApiEvent end = events.Single(row => row.RequestId == expectedRequestId); //Used in assert
        Assert.AreEqual("EndShowRequest", end.RequestType);
        Assert.AreEqual(expectedStatusCode, end.StatusCode);
        Assert.IsTrue(end.Success);
        Assert.IsNull(end.Error);
        Assert.AreEqual(expectedVersion, end.Version);
        using JsonDocument responseJson = JsonDocument.Parse(end.ResponseJson!);
        Assert.IsFalse(responseJson.RootElement
            .GetProperty("data").GetProperty("playing").GetBoolean());

        // The restore command was logged after the dim command.
        CommandEvent restore = commands.Single(row => row.Version == expectedVersion); //Used in assert
        Assert.AreEqual("SetLightsBrightnessCommand", restore.CommandType);
        Assert.IsTrue(restore.VersionChanged);
    }
}
