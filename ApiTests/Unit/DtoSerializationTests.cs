using System.Text.Json;
using SCADAHMI_API.Contracts.DTOs;
using SCADAHMI_API.Contracts.Requests.CreateDevice;
using SCADAHMI_API.Contracts.Requests.RemoveDevice;
using SCADAHMI_API.Services;
using SCADAHMI_Project;

namespace ApiTests.Unit;

/// <summary>
/// Test class for the JSON contracts shared with API clients. Covers mapping
/// domain devices to state DTOs and the polymorphic request/response payloads
/// that use the $type discriminator.
/// </summary>
[TestCategory("Unit")]
[TestClass]
public sealed class DtoSerializationTests
{
    /// <summary>
    /// HelloDevice name shared by the factory, snapshot, and round-trip
    /// fixtures. Used by DeviceStateDtoFactory_MapsHelloDevices,
    /// Snapshot_SerializesDiscriminators, and Snapshot_RoundTripsWithDerivedTypes.
    /// </summary>
    private const string ExpectedHelloName = "hello";

    /// <summary>
    /// HelloDevice message shared by the factory, snapshot, and round-trip
    /// fixtures. Used by DeviceStateDtoFactory_MapsHelloDevices,
    /// Snapshot_SerializesDiscriminators, and Snapshot_RoundTripsWithDerivedTypes.
    /// </summary>
    private const string ExpectedHelloMessage = "hi";

    /// <summary>
    /// Lights device name shared by the factory and snapshot fixtures.
    /// Used by DeviceStateDtoFactory_MapsLights,
    /// Snapshot_SerializesDiscriminators, and Snapshot_RoundTripsWithDerivedTypes.
    /// </summary>
    private const string ExpectedLightsName = "lights";

    /// <summary>
    /// Red channel value shared by the Lights fixtures and the create-request
    /// assertion. Used by DeviceStateDtoFactory_MapsLights,
    /// Snapshot_SerializesDiscriminators, Snapshot_RoundTripsWithDerivedTypes,
    /// and CreateRequest_DeserializesEachDiscriminator.
    /// </summary>
    private const byte ExpectedRed = 1;

    /// <summary>
    /// Green channel value shared by the Lights fixtures. Used by
    /// DeviceStateDtoFactory_MapsLights, Snapshot_SerializesDiscriminators,
    /// and Snapshot_RoundTripsWithDerivedTypes.
    /// </summary>
    private const byte ExpectedGreen = 2;

    /// <summary>
    /// Blue channel value shared by the Lights fixtures. Used by
    /// DeviceStateDtoFactory_MapsLights, Snapshot_SerializesDiscriminators,
    /// and Snapshot_RoundTripsWithDerivedTypes.
    /// </summary>
    private const byte ExpectedBlue = 3;

    /// <summary>
    /// Web-default serializer options, matching the casing and discriminator
    /// behaviour configured by the API. Used by every serialization test:
    /// Snapshot_SerializesDiscriminators, Snapshot_RoundTripsWithDerivedTypes,
    /// CreateRequest_DeserializesEachDiscriminator,
    /// RemoveRequest_DeserializesEachDiscriminator, and UnknownDiscriminator_Throws.
    /// </summary>
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    /// <summary>
    /// Creating a state DTO from a HelloDevice with a name and message should
    /// produce a HelloDeviceStateDto with the same identity and values.
    /// </summary>
    [TestMethod]
    public void DeviceStateDtoFactory_MapsHelloDevices()
    {
        // Arrange
        HelloDevice device = new() { Name = ExpectedHelloName, Message = ExpectedHelloMessage };

        // Act
        DeviceStateDto dto = DeviceStateDtoFactory.Create(device);

        // Assert
        Assert.IsTrue(dto is HelloDeviceStateDto);
        HelloDeviceStateDto hello = (HelloDeviceStateDto)dto; //Used in assert
        Assert.AreEqual(device.Guid, hello.Guid);
        Assert.AreEqual(ExpectedHelloName, hello.Name);
        Assert.AreEqual(ExpectedHelloMessage, hello.Message);
    }

    /// <summary>
    /// Creating a state DTO from Lights with dim state, brightness bounds, and
    /// RGB values should produce a LightsStateDto with the same values.
    /// </summary>
    [TestMethod]
    public void DeviceStateDtoFactory_MapsLights()
    {
        // Arrange
        const ushort expectedMinimumBrightness = 20;
        const ushort expectedMaximumBrightness = 80;
        Lights device = new()
        {
            Name = ExpectedLightsName,
            IsDimmed = true,
            MinimumBrightness = expectedMinimumBrightness,
            MaximumBrightness = expectedMaximumBrightness,
            Red = ExpectedRed,
            Green = ExpectedGreen,
            Blue = ExpectedBlue
        };

        // Act
        DeviceStateDto dto = DeviceStateDtoFactory.Create(device);

        // Assert
        Assert.IsTrue(dto is LightsStateDto);
        LightsStateDto lights = (LightsStateDto)dto; //Used in assert
        Assert.AreEqual(device.Guid, lights.Guid);
        Assert.AreEqual(ExpectedLightsName, lights.Name);
        Assert.IsTrue(lights.IsDimmed);
        Assert.AreEqual(expectedMinimumBrightness, lights.MinimumBrightness);
        Assert.AreEqual(expectedMaximumBrightness, lights.MaximumBrightness);
        Assert.AreEqual(ExpectedRed, lights.Red);
        Assert.AreEqual(ExpectedGreen, lights.Green);
        Assert.AreEqual(ExpectedBlue, lights.Blue);
    }

    /// <summary>
    /// Creating a state DTO with an unsupported Device type should throw a
    /// NotSupportedException.
    /// </summary>
    [TestMethod]
    public void DeviceStateDtoFactory_UnsupportedDevice_Throws()
    {
        // Arrange
        UnknownDevice device = new();

        // Act
        Action act = () => DeviceStateDtoFactory.Create(device);

        // Assert
        Assert.ThrowsExactly<NotSupportedException>(act);
    }

    /// <summary>
    /// Serializing a snapshot where the devices are derived DTO types should
    /// write the $type discriminator for each device.
    /// </summary>
    [TestMethod]
    public void Snapshot_SerializesDiscriminators()
    {
        // Arrange
        DeviceSnapshotDto snapshot = new(5,
        [
            new HelloDeviceStateDto(Guid.NewGuid(), ExpectedHelloName, ExpectedHelloMessage),
            new LightsStateDto(
                Guid.NewGuid(),
                ExpectedLightsName,
                false,
                10,
                100,
                ExpectedRed,
                ExpectedGreen,
                ExpectedBlue)
        ]);
        int expectedDeviceCount = 2;

        // Act
        string json = JsonSerializer.Serialize(snapshot, JsonOptions);
        using JsonDocument document = JsonDocument.Parse(json);
        JsonElement devices = document.RootElement.GetProperty("devices");

        // Assert
        Assert.AreEqual(expectedDeviceCount, devices.GetArrayLength());
        Assert.AreEqual("helloDevice", devices[0].GetProperty("$type").GetString());
        Assert.AreEqual("lights", devices[1].GetProperty("$type").GetString());
    }

    /// <summary>
    /// Deserializing a serialized snapshot with derived device DTOs should
    /// restore the version, device count, and device-specific values.
    /// </summary>
    [TestMethod]
    public void Snapshot_RoundTripsWithDerivedTypes()
    {
        // Arrange
        const ushort expectedMinimumBrightness = 20;
        const ushort expectedMaximumBrightness = 80;
        Guid helloGuid = Guid.NewGuid(); //Used in assert
        Guid lightsGuid = Guid.NewGuid(); //Used in assert
        int expectedVersion = 7;
        int expectedDeviceCount = 2;
        DeviceSnapshotDto snapshot = new(expectedVersion,
        [
            new HelloDeviceStateDto(helloGuid, ExpectedHelloName, ExpectedHelloMessage),
            new LightsStateDto(
                lightsGuid,
                ExpectedLightsName,
                true,
                expectedMinimumBrightness,
                expectedMaximumBrightness,
                ExpectedRed,
                ExpectedGreen,
                ExpectedBlue)
        ]);

        // Act
        string json = JsonSerializer.Serialize(snapshot, JsonOptions);
        DeviceSnapshotDto? result =
            JsonSerializer.Deserialize<DeviceSnapshotDto>(json, JsonOptions);

        // Assert
        // The deserialized snapshot keeps its version and device count.
        Assert.IsNotNull(result);
        Assert.AreEqual(expectedVersion, result.Version);
        Assert.HasCount(expectedDeviceCount, result.Devices);

        // The first device round-trips as the HelloDevice DTO.
        HelloDeviceStateDto hello = (HelloDeviceStateDto)result.Devices[0]; //Used in assert
        Assert.AreEqual(helloGuid, hello.Guid);
        Assert.AreEqual(ExpectedHelloMessage, hello.Message);

        // The second device round-trips as the Lights DTO.
        LightsStateDto lights = (LightsStateDto)result.Devices[1]; //Used in assert
        Assert.AreEqual(lightsGuid, lights.Guid);
        Assert.IsTrue(lights.IsDimmed);
        Assert.AreEqual(expectedMinimumBrightness, lights.MinimumBrightness);
        Assert.AreEqual(ExpectedBlue, lights.Blue);
    }

    /// <summary>
    /// Deserializing create requests with helloDevice and lights payloads
    /// should produce the matching payload types.
    /// </summary>
    [TestMethod]
    public void CreateRequest_DeserializesEachDiscriminator()
    {
        // Arrange
        string helloJson = """{"requestId":"h","payload":{"$type":"helloDevice","message":"hi"}}""";
        string lightsJson = """{"requestId":"l","payload":{"$type":"lights","red":1}}""";

        // Act
        CreateDeviceRequest? hello =
            JsonSerializer.Deserialize<CreateDeviceRequest>(helloJson, JsonOptions);
        CreateDeviceRequest? lights =
            JsonSerializer.Deserialize<CreateDeviceRequest>(lightsJson, JsonOptions);

        // Assert
        Assert.IsTrue(hello!.Payload is CreateHelloDevicePayload);
        Assert.IsTrue(lights!.Payload is CreateLightsPayload);
        Assert.AreEqual(ExpectedRed, ((CreateLightsPayload)lights.Payload!).Red);
    }

    /// <summary>
    /// Deserializing a remove request with a helloDevice payload should
    /// produce a RemoveHelloDevicePayload carrying the supplied GUID.
    /// </summary>
    [TestMethod]
    public void RemoveRequest_DeserializesEachDiscriminator()
    {
        // Arrange
        Guid expectedGuid = Guid.NewGuid();

        // Act
        RemoveDeviceRequest? request = JsonSerializer.Deserialize<RemoveDeviceRequest>(
            $$$"""{"requestId":"r","payload":{"$type":"helloDevice","guid":"{{{expectedGuid}}}"}}""",
            JsonOptions);

        // Assert
        Assert.IsTrue(request!.Payload is RemoveHelloDevicePayload);
        Assert.AreEqual(expectedGuid, request.Payload!.Guid);
    }

    /// <summary>
    /// Deserializing a request with an unknown discriminator should throw a
    /// JsonException.
    /// </summary>
    [TestMethod]
    public void UnknownDiscriminator_Throws()
    {
        // Arrange
        string json = """{"requestId":"x","payload":{"$type":"unknown"}}""";

        // Act
        void act() => JsonSerializer.Deserialize<CreateDeviceRequest>(json, JsonOptions);

        // Assert
        Assert.ThrowsExactly<JsonException>(act);
    }

    /// <summary>
    /// Used in DeviceStateDtoFactory_UnsupportedDevice_Throws()
    /// </summary>
    private sealed class UnknownDevice : Device
    {
        public override string Name { get; set; } = nameof(UnknownDevice);
    }
}
