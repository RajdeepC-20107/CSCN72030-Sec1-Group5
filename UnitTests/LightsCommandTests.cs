namespace UnitTests;

using SCADAHMI_Project;

[TestClass]
public sealed class LightsCommandTests
{
    private static Lights NewLights(DeviceRegistry registry) =>
        LightsManager.CreateDevice(
            new CreateLightsArgs(null, null, 10, 20, 30), registry)!;

    private static void SetRgb(
        DeviceRegistry registry, List<Lights> lights, byte? red, byte? green, byte? blue) =>
        CommandBus.Publish(
            new SetLightsRGBCommand(),
            new SetLightsRGBCommandArgs(lights, red, green, blue),
            registry);

    private static void Rename(DeviceRegistry registry, Dictionary<Device, string> names) =>
        CommandBus.Publish(
            new RenameDeviceCommand(),
            new RenameDeviceCommandArgs(names),
            registry);

    [TestMethod]
    public void SetRgbChangesEveryGivenColourAndBumpsTheVersion()
    {
        DeviceRegistry registry = new();
        Lights lights = NewLights(registry);
        int before = registry.Version;

        SetRgb(registry, [lights], 100, 110, 120);

        Assert.AreEqual((byte)100, lights.Red);
        Assert.AreEqual((byte)110, lights.Green);
        Assert.AreEqual((byte)120, lights.Blue);
        Assert.AreEqual(before + 1, registry.Version);
    }

    [TestMethod]
    public void SetRgbLeavesColoursThatWereNotGivenAlone()
    {
        DeviceRegistry registry = new();
        Lights lights = NewLights(registry);

        SetRgb(registry, [lights], 200, null, null);

        Assert.AreEqual((byte)200, lights.Red);
        Assert.AreEqual((byte)20, lights.Green);
        Assert.AreEqual((byte)30, lights.Blue);
    }

    [TestMethod]
    public void SetRgbWithNoColoursChangesNothingAndKeepsTheVersion()
    {
        DeviceRegistry registry = new();
        Lights lights = NewLights(registry);
        int before = registry.Version;

        SetRgb(registry, [lights], null, null, null);

        Assert.AreEqual((byte)10, lights.Red);
        Assert.AreEqual(before, registry.Version);
    }

    [TestMethod]
    public void SetRgbWithTheSameColoursKeepsTheVersion()
    {
        DeviceRegistry registry = new();
        Lights lights = NewLights(registry);
        int before = registry.Version;

        SetRgb(registry, [lights], 10, 20, 30);

        Assert.AreEqual(before, registry.Version);
    }

    [TestMethod]
    public void SetRgbIgnoresLightsThatAreNotSubscribed()
    {
        DeviceRegistry registry = new();
        Lights stranger = new();
        int before = registry.Version;

        SetRgb(registry, [stranger], 1, 2, 3);

        Assert.AreEqual((byte)255, stranger.Red);
        Assert.AreEqual(before, registry.Version);
    }

    [TestMethod]
    public void SetRgbChangesOnlyTheLightsInTheList()
    {
        DeviceRegistry registry = new();
        Lights first = NewLights(registry);
        Lights second = NewLights(registry);

        SetRgb(registry, [first], 0, 0, 0);

        Assert.AreEqual((byte)0, first.Red);
        Assert.AreEqual((byte)10, second.Red);
    }

    [TestMethod]
    public void RenameChangesTheNameAndBumpsTheVersion()
    {
        DeviceRegistry registry = new();
        Lights lights = NewLights(registry);
        int before = registry.Version;

        Rename(registry, new() { { lights, "Ceiling" } });

        Assert.AreEqual("Ceiling", lights.Name);
        Assert.AreEqual(before + 1, registry.Version);
    }

    [TestMethod]
    public void RenameToTheCurrentNameKeepsTheVersion()
    {
        DeviceRegistry registry = new();
        Lights lights = NewLights(registry);
        int before = registry.Version;

        Rename(registry, new() { { lights, lights.Name } });

        Assert.AreEqual(before, registry.Version);
    }

    [TestMethod]
    public void RenameIgnoresDevicesThatAreNotSubscribed()
    {
        DeviceRegistry registry = new();
        Lights stranger = new();
        int before = registry.Version;

        Rename(registry, new() { { stranger, "Ghost" } });

        Assert.AreEqual(nameof(Lights), stranger.Name);
        Assert.AreEqual(before, registry.Version);
    }

    [TestMethod]
    public void RenameWorksOnSeveralDevicesOfDifferentTypesAtOnce()
    {
        DeviceRegistry registry = new();
        Lights lights = NewLights(registry);
        HelloDevice hello = HelloDeviceManager.CreateDevice(new(), registry)!;

        Rename(registry, new() { { lights, "Ceiling" }, { hello, "Greeter" } });

        Assert.AreEqual("Ceiling", lights.Name);
        Assert.AreEqual("Greeter", hello.Name);
    }
}
