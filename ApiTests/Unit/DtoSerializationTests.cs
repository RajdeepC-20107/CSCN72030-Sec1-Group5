using System.Text.Json;
using System.Text.Json.Serialization;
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
    /// Serializer options that match Program.cs: web defaults (camelCase and
    /// case-insensitive matching), null members omitted, and enums written as
    /// strings. Used by every serialization test:
    /// Snapshot_SerializesDiscriminators, Snapshot_RoundTripsWithDerivedTypes,
    /// CreateRequest_DeserializesEachDiscriminator,
    /// RemoveRequest_DeserializesEachDiscriminator, and UnknownDiscriminator_Throws.
    /// </summary>
    private static readonly JsonSerializerOptions JsonOptions = CreateJsonOptions();

    /// <summary>
    /// Builds serializer options that mirror the API's JSON configuration.
    /// </summary>
    private static JsonSerializerOptions CreateJsonOptions()
    {
        JsonSerializerOptions options = new(JsonSerializerDefaults.Web)
        {
            DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull
        };
        options.Converters.Add(new JsonStringEnumConverter());
        return options;
    }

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
        Assert.AreEqual(device.Brightness, lights.Brightness);
        Assert.AreEqual(device.TargetBrightness, lights.TargetBrightness);
        Assert.AreEqual(device.Status.ToString(), lights.Status);
        Assert.IsNull(lights.LastReading);
    }

    /// <summary>
    /// Creating a state DTO from a StereoSpeaker should map its position,
    /// volume limits, balance, equalizer bands, and status.
    /// </summary>
    [TestMethod]
    public void DeviceStateDtoFactory_MapsStereoSpeakers()
    {
        // Arrange
        const double expectedMaxVolume = 70;
        StereoSpeaker device = new(StereoSpeaker.SpeakerPosition.Center)
        {
            Name = "speaker",
            MaxVolume = expectedMaxVolume
        };

        // Act
        DeviceStateDto dto = DeviceStateDtoFactory.Create(device);

        // Assert
        Assert.IsTrue(dto is StereoSpeakerStateDto);
        StereoSpeakerStateDto speaker = (StereoSpeakerStateDto)dto; //Used in assert
        Assert.AreEqual(device.Guid, speaker.Guid);
        Assert.AreEqual("speaker", speaker.Name);
        Assert.AreEqual("Center", speaker.Position);
        Assert.AreEqual(device.Volume, speaker.Volume);
        Assert.AreEqual(expectedMaxVolume, speaker.MaxVolume);
        Assert.AreEqual(device.Balance, speaker.Balance);
        CollectionAssert.AreEqual(device.EqualizationBands, speaker.EqualizationBands);
        Assert.AreEqual(device.Status.ToString(), speaker.Status);
        Assert.IsNull(speaker.LastReading);
    }

    /// <summary>
    /// Creating a state DTO from a Projector should map its power, brightness,
    /// focus, keystone values, and status.
    /// </summary>
    [TestMethod]
    public void DeviceStateDtoFactory_MapsProjectors()
    {
        // Arrange
        const double expectedTargetBrightness = 65;
        Projector device = new()
        {
            Name = "projector",
            PowerOn = true,
            TargetBrightness = expectedTargetBrightness
        };

        // Act
        DeviceStateDto dto = DeviceStateDtoFactory.Create(device);

        // Assert
        Assert.IsTrue(dto is ProjectorStateDto);
        ProjectorStateDto projector = (ProjectorStateDto)dto; //Used in assert
        Assert.AreEqual(device.Guid, projector.Guid);
        Assert.AreEqual("projector", projector.Name);
        Assert.IsTrue(projector.PowerOn);
        Assert.AreEqual(device.Brightness, projector.Brightness);
        Assert.AreEqual(expectedTargetBrightness, projector.TargetBrightness);
        Assert.AreEqual(device.Focus, projector.Focus);
        Assert.AreEqual(device.KeystoneHorizontal, projector.KeystoneHorizontal);
        Assert.AreEqual(device.KeystoneVertical, projector.KeystoneVertical);
        Assert.AreEqual(device.Status.ToString(), projector.Status);
        Assert.IsNull(projector.LastReading);
    }

    /// <summary>
    /// Creating a state DTO from an AirConditioner should map its measured
    /// temperature, target, mode, and status.
    /// </summary>
    [TestMethod]
    public void DeviceStateDtoFactory_MapsAirConditioners()
    {
        // Arrange
        const double expectedTargetTemperature = 19;
        const string expectedMode = "Cool";
        AirConditioner device = new()
        {
            Name = "air conditioner",
            TargetTemperature = expectedTargetTemperature,
            Mode = expectedMode
        };

        // Act
        DeviceStateDto dto = DeviceStateDtoFactory.Create(device);

        // Assert
        Assert.IsTrue(dto is AirConditionerStateDto);
        AirConditionerStateDto airConditioner = (AirConditionerStateDto)dto; //Used in assert
        Assert.AreEqual(device.Guid, airConditioner.Guid);
        Assert.AreEqual("air conditioner", airConditioner.Name);
        Assert.AreEqual(device.Temperature, airConditioner.Temperature);
        Assert.AreEqual(expectedTargetTemperature, airConditioner.TargetTemperature);
        Assert.AreEqual(expectedMode, airConditioner.Mode);
        Assert.AreEqual(device.Status.ToString(), airConditioner.Status);
        Assert.IsNull(airConditioner.LastReading);
    }

    /// <summary>
    /// Creating a state DTO from a MotionSensor with an occupied-seat sample
    /// should project the occupied seat numbers, not the bit array.
    /// </summary>
    [TestMethod]
    public void DeviceStateDtoFactory_MapsMotionSensors()
    {
        // Arrange
        string path = Path.Combine(
            Path.GetTempPath(), $"scada-seats-{Guid.NewGuid():N}.csv");
        int[] expectedSeats = [1, 3];

        try
        {
            File.WriteAllText(path, "2026-11-16T19:00:00,5,seats,Ok\n");
            MotionSensor device = new(path) { Name = "motion sensor" };
            device.Read();

            // Act
            DeviceStateDto dto = DeviceStateDtoFactory.Create(device);

            // Assert
            Assert.IsTrue(dto is MotionSensorStateDto);
            MotionSensorStateDto sensor = (MotionSensorStateDto)dto; //Used in assert
            Assert.AreEqual(device.Guid, sensor.Guid);
            Assert.AreEqual("motion sensor", sensor.Name);
            CollectionAssert.AreEqual(expectedSeats, sensor.OccupiedSeats.ToArray());
            Assert.AreEqual(device.Status.ToString(), sensor.Status);
            Assert.IsNotNull(sensor.LastReading);
            Assert.AreEqual(device.LastReading!.Value, sensor.LastReading!.Value);
        }
        finally
        {
            File.Delete(path);
        }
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
                ExpectedBlue,
                65,
                70,
                "Ok",
                null),
            new StereoSpeakerStateDto(
                Guid.NewGuid(), "speaker", "Center", 10, 70, 0, [0, 0, 0, 0, 0], "Ok", null),
            new ProjectorStateDto(
                Guid.NewGuid(), "projector", true, 80, 85, 50, 0, 0, "Ok", null),
            new AirConditionerStateDto(
                Guid.NewGuid(), "air conditioner", 22, 19, "Cool", "Ok", null),
            new MotionSensorStateDto(
                Guid.NewGuid(), "motion sensor", [1, 3], "Ok", null)
        ]);
        const int expectedDeviceCount = 6;

        // Act
        string json = JsonSerializer.Serialize(snapshot, JsonOptions);
        using JsonDocument document = JsonDocument.Parse(json);
        JsonElement devices = document.RootElement.GetProperty("devices");

        // Assert
        Assert.AreEqual(expectedDeviceCount, devices.GetArrayLength());
        Assert.AreEqual("helloDevice", devices[0].GetProperty("$type").GetString());
        Assert.AreEqual("lights", devices[1].GetProperty("$type").GetString());
        Assert.AreEqual("stereoSpeaker", devices[2].GetProperty("$type").GetString());
        Assert.AreEqual("projector", devices[3].GetProperty("$type").GetString());
        Assert.AreEqual("airConditioner", devices[4].GetProperty("$type").GetString());
        Assert.AreEqual("motionSensor", devices[5].GetProperty("$type").GetString());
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
        const double expectedBrightness = 65;
        const double expectedTargetBrightness = 70;
        const string expectedStatus = "Ok";
        const string expectedSpeakerPosition = "Center";
        const double expectedSpeakerMaxVolume = 70;
        const double expectedProjectorTargetBrightness = 85;
        const double expectedTargetTemperature = 19;
        const string expectedMode = "Cool";
        int[] expectedSeats = [1, 3];
        Guid helloGuid = Guid.NewGuid(); //Used in assert
        Guid lightsGuid = Guid.NewGuid(); //Used in assert
        Guid speakerGuid = Guid.NewGuid(); //Used in assert
        Guid projectorGuid = Guid.NewGuid(); //Used in assert
        Guid airConditionerGuid = Guid.NewGuid(); //Used in assert
        Guid motionSensorGuid = Guid.NewGuid(); //Used in assert
        int expectedVersion = 7;
        int expectedDeviceCount = 6;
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
                ExpectedBlue,
                expectedBrightness,
                expectedTargetBrightness,
                expectedStatus,
                null),
            new StereoSpeakerStateDto(
                speakerGuid, "speaker", expectedSpeakerPosition, 10,
                expectedSpeakerMaxVolume, 0, [0, 0, 0, 0, 0], expectedStatus, null),
            new ProjectorStateDto(
                projectorGuid, "projector", true, 80,
                expectedProjectorTargetBrightness, 50, 0, 0, expectedStatus, null),
            new AirConditionerStateDto(
                airConditionerGuid, "air conditioner", 22,
                expectedTargetTemperature, expectedMode, expectedStatus, null),
            new MotionSensorStateDto(
                motionSensorGuid, "motion sensor", expectedSeats, expectedStatus, null)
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
        Assert.AreEqual(expectedBrightness, lights.Brightness);
        Assert.AreEqual(expectedTargetBrightness, lights.TargetBrightness);
        Assert.AreEqual(expectedStatus, lights.Status);
        Assert.IsNull(lights.LastReading);

        // The third device round-trips as the StereoSpeaker DTO.
        StereoSpeakerStateDto speaker = (StereoSpeakerStateDto)result.Devices[2]; //Used in assert
        Assert.AreEqual(speakerGuid, speaker.Guid);
        Assert.AreEqual(expectedSpeakerPosition, speaker.Position);
        Assert.AreEqual(expectedSpeakerMaxVolume, speaker.MaxVolume);

        // The fourth device round-trips as the Projector DTO.
        ProjectorStateDto projector = (ProjectorStateDto)result.Devices[3]; //Used in assert
        Assert.AreEqual(projectorGuid, projector.Guid);
        Assert.IsTrue(projector.PowerOn);
        Assert.AreEqual(expectedProjectorTargetBrightness, projector.TargetBrightness);

        // The fifth device round-trips as the AirConditioner DTO.
        AirConditionerStateDto airConditioner =
            (AirConditionerStateDto)result.Devices[4]; //Used in assert
        Assert.AreEqual(airConditionerGuid, airConditioner.Guid);
        Assert.AreEqual(expectedTargetTemperature, airConditioner.TargetTemperature);
        Assert.AreEqual(expectedMode, airConditioner.Mode);

        // The sixth device round-trips as the MotionSensor DTO.
        MotionSensorStateDto motionSensor =
            (MotionSensorStateDto)result.Devices[5]; //Used in assert
        Assert.AreEqual(motionSensorGuid, motionSensor.Guid);
        CollectionAssert.AreEqual(expectedSeats, motionSensor.OccupiedSeats.ToArray());
    }

    /// <summary>
    /// Deserializing create requests with each device discriminator should
    /// produce the matching payload type and values.
    /// </summary>
    [TestMethod]
    public void CreateRequest_DeserializesEachDiscriminator()
    {
        // Arrange
        const double expectedMaxVolume = 70;
        const double expectedTargetTemperature = 19;
        string helloJson = """{"requestId":"h","payload":{"$type":"helloDevice","message":"hi"}}""";
        string lightsJson = """{"requestId":"l","payload":{"$type":"lights","red":1}}""";
        string speakerJson = """{"requestId":"s","payload":{"$type":"stereoSpeaker","position":"Center","maxVolume":70}}""";
        string projectorJson = """{"requestId":"p","payload":{"$type":"projector"}}""";
        string airConditionerJson = """{"requestId":"a","payload":{"$type":"airConditioner","targetTemperature":19}}""";
        string motionSensorJson = """{"requestId":"m","payload":{"$type":"motionSensor"}}""";

        // Act
        CreateDeviceRequest? hello =
            JsonSerializer.Deserialize<CreateDeviceRequest>(helloJson, JsonOptions);
        CreateDeviceRequest? lights =
            JsonSerializer.Deserialize<CreateDeviceRequest>(lightsJson, JsonOptions);
        CreateDeviceRequest? speaker =
            JsonSerializer.Deserialize<CreateDeviceRequest>(speakerJson, JsonOptions);
        CreateDeviceRequest? projector =
            JsonSerializer.Deserialize<CreateDeviceRequest>(projectorJson, JsonOptions);
        CreateDeviceRequest? airConditioner =
            JsonSerializer.Deserialize<CreateDeviceRequest>(airConditionerJson, JsonOptions);
        CreateDeviceRequest? motionSensor =
            JsonSerializer.Deserialize<CreateDeviceRequest>(motionSensorJson, JsonOptions);

        // Assert
        Assert.IsTrue(hello!.Payload is CreateHelloDevicePayload);
        Assert.IsTrue(lights!.Payload is CreateLightsPayload);
        Assert.AreEqual(ExpectedRed, ((CreateLightsPayload)lights.Payload!).Red);
        Assert.IsTrue(speaker!.Payload is CreateStereoSpeakerPayload);
        Assert.AreEqual("Center", ((CreateStereoSpeakerPayload)speaker.Payload!).Position);
        Assert.AreEqual(expectedMaxVolume, ((CreateStereoSpeakerPayload)speaker.Payload!).MaxVolume);
        Assert.IsTrue(projector!.Payload is CreateProjectorPayload);
        Assert.IsTrue(airConditioner!.Payload is CreateAirConditionerPayload);
        Assert.AreEqual(expectedTargetTemperature,
            ((CreateAirConditionerPayload)airConditioner.Payload!).TargetTemperature);
        Assert.IsTrue(motionSensor!.Payload is CreateMotionSensorPayload);
    }

    /// <summary>
    /// Deserializing a remove request with each device discriminator should
    /// produce the matching payload type carrying the supplied GUID.
    /// </summary>
    [TestMethod]
    public void RemoveRequest_DeserializesEachDiscriminator()
    {
        // Arrange
        Guid expectedGuid = Guid.NewGuid();
        (string Discriminator, Type PayloadType)[] cases =
        [
            ("helloDevice", typeof(RemoveHelloDevicePayload)),
            ("lights", typeof(RemoveLightsPayload)),
            ("stereoSpeaker", typeof(RemoveStereoSpeakerPayload)),
            ("projector", typeof(RemoveProjectorPayload)),
            ("airConditioner", typeof(RemoveAirConditionerPayload)),
            ("motionSensor", typeof(RemoveMotionSensorPayload))
        ];

        // Act
        List<(Type Expected, RemoveDeviceRequest? Request)> requests = [];
        foreach ((string discriminator, Type payloadType) in cases)
        {
            string json = $$$"""
                {"requestId":"r","payload":{"$type":"{{{discriminator}}}","guid":"{{{expectedGuid}}}"}}
                """;
            RemoveDeviceRequest? request =
                JsonSerializer.Deserialize<RemoveDeviceRequest>(json, JsonOptions);
            requests.Add((payloadType, request));
        }

        // Assert
        foreach ((Type expectedType, RemoveDeviceRequest? request) in requests)
        {
            Assert.IsNotNull(request);
            RemoveDevicePayload payload = request.Payload!; //Used in assert
            Assert.AreEqual(expectedType, payload.GetType());
            Assert.AreEqual(expectedGuid, payload.Guid);
        }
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
