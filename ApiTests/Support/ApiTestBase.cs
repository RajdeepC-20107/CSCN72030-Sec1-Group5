using System.Net;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.Extensions.DependencyInjection;
using SCADAHMI_API.Contracts.DTOs;
using SCADAHMI_API.Data;

namespace ApiTests.Support;

/// <summary>
/// Starts a fresh API host and temporary database for each test.
/// </summary>
public abstract class ApiTestBase
{
    /// <summary>Options that match the API's JSON configuration.</summary>
    protected static readonly JsonSerializerOptions JsonOptions = CreateJsonOptions();

    /// <summary>Builds web-default options plus null omission and string enums.</summary>
    private static JsonSerializerOptions CreateJsonOptions()
    {
        JsonSerializerOptions options = new(JsonSerializerDefaults.Web)
        {
            DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull
        };
        options.Converters.Add(new JsonStringEnumConverter());
        return options;
    }

    protected ApiFactory Factory = null!;
    protected HttpClient Client = null!;

    [TestInitialize]
    public void CreateApiHost()
    {
        Factory = new ApiFactory();
        Client = Factory.CreateClient();
    }

    [TestCleanup]
    public void DisposeApiHost()
    {
        Client.Dispose();
        Factory.Dispose();
    }

    /// <summary>Posts raw JSON so polymorphic payloads are exercised at the wire level.</summary>
    protected Task<HttpResponseMessage> PostJsonAsync(string path, string json) =>
        Client.PostAsync(path, new StringContent(json, Encoding.UTF8, "application/json"));

    /// <summary>Reads a response body as a detached JSON element.</summary>
    protected static async Task<JsonElement> ReadJsonAsync(HttpResponseMessage response)
    {
        string json = await response.Content.ReadAsStringAsync();
        using JsonDocument document = JsonDocument.Parse(json);
        return document.RootElement.Clone();
    }

    /// <summary>Runs a database query in a fresh scope.</summary>
    protected async Task<T> WithDbAsync<T>(Func<AppDbContext, Task<T>> query)
    {
        using IServiceScope scope = Factory.Services.CreateScope();
        return await query(Factory.CreateDbContext(scope));
    }

    /// <summary>Polls a database read until the predicate is satisfied.</summary>
    protected static Task<T> EventuallyAsync<T>(
        Func<Task<T>> read,
        Func<T, bool> predicate,
        int timeoutMilliseconds = 5_000) =>
        TestWait.UntilAsync(read, predicate, timeoutMilliseconds);

    /// <summary>Creates a device from a raw JSON payload and returns its id.</summary>
    protected async Task<Guid> CreateDeviceAsync(string requestId, string payloadJson)
    {
        HttpResponseMessage response = await PostJsonAsync("/api/devices/create",
            $$"""
            {
              "requestId": {{JsonSerializer.Serialize(requestId)}},
              "payload": {{payloadJson}}
            }
            """);
        Assert.AreEqual(HttpStatusCode.OK, response.StatusCode);
        return (await ReadJsonAsync(response))
            .GetProperty("data").GetProperty("guid").GetGuid();
    }

    /// <summary>Creates a HelloDevice and returns its id.</summary>
    protected async Task<Guid> CreateHelloDeviceAsync(
        string requestId,
        string message = "hello")
    {
        HttpResponseMessage response = await PostJsonAsync("/api/devices/create",
            $$$"""
            {
              "requestId": {{{JsonSerializer.Serialize(requestId)}}},
              "payload": {
                "$type": "helloDevice",
                "message": {{{JsonSerializer.Serialize(message)}}}
              }
            }
            """);
        Assert.AreEqual(HttpStatusCode.OK, response.StatusCode);
        return (await ReadJsonAsync(response))
            .GetProperty("data").GetProperty("guid").GetGuid();
    }

    /// <summary>Creates a Lights device and returns its id.</summary>
    protected async Task<Guid> CreateLightsDeviceAsync(
        string requestId,
        int? minimumBrightness = null,
        int? maximumBrightness = null,
        int? red = null,
        int? green = null,
        int? blue = null)
    {
        static string Json(int? value) => value?.ToString() ?? "null";

        HttpResponseMessage response = await PostJsonAsync("/api/devices/create",
            $$$"""
            {
              "requestId": {{{JsonSerializer.Serialize(requestId)}}},
              "payload": {
                "$type": "lights",
                "minimumBrightness": {{{Json(minimumBrightness)}}},
                "maximumBrightness": {{{Json(maximumBrightness)}}},
                "red": {{{Json(red)}}},
                "green": {{{Json(green)}}},
                "blue": {{{Json(blue)}}}
              }
            }
            """);
        Assert.AreEqual(HttpStatusCode.OK, response.StatusCode);
        return (await ReadJsonAsync(response))
            .GetProperty("data").GetProperty("guid").GetGuid();
    }

    /// <summary>Fetches the current snapshot.</summary>
    protected async Task<DeviceSnapshotDto> GetSnapshotAsync()
    {
        DeviceSnapshotDto? snapshot =
            await Client.GetFromJsonAsync<DeviceSnapshotDto>("/api/devices", JsonOptions);
        Assert.IsNotNull(snapshot);
        return snapshot;
    }
}
