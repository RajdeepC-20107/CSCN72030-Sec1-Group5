namespace UnitTests;

using SCADAHMI_Project;

[TestClass]
public sealed class LightsTests
{
    [TestMethod]
    public void DefaultsAreTenToOneHundredAndWhite()
    {
        Lights lights = new();

        Assert.AreEqual((ushort)10, lights.MinimumBrightness);
        Assert.AreEqual((ushort)100, lights.MaximumBrightness);
        Assert.AreEqual((byte)255, lights.Red);
        Assert.AreEqual((byte)255, lights.Green);
        Assert.AreEqual((byte)255, lights.Blue);
    }

    [TestMethod]
    public void BrightnessAboveOneHundredIsClampedToOneHundred()
    {
        Lights lights = new();

        lights.MaximumBrightness = 150;
        lights.MinimumBrightness = 500;

        Assert.AreEqual((ushort)100, lights.MaximumBrightness);
        Assert.AreEqual((ushort)100, lights.MinimumBrightness);
    }

    [TestMethod]
    public void RaisingMinimumAboveMaximumPushesMaximumUp()
    {
        Lights lights = new();
        lights.MaximumBrightness = 50;

        lights.MinimumBrightness = 80;

        Assert.AreEqual((ushort)80, lights.MinimumBrightness);
        Assert.AreEqual((ushort)80, lights.MaximumBrightness);
    }

    [TestMethod]
    public void LoweringMaximumBelowMinimumPullsMinimumDown()
    {
        Lights lights = new();
        lights.MinimumBrightness = 40;

        lights.MaximumBrightness = 20;

        Assert.AreEqual((ushort)20, lights.MaximumBrightness);
        Assert.AreEqual((ushort)20, lights.MinimumBrightness);
    }

    [TestMethod]
    public void ChangingMinimumWithinTheRangeLeavesMaximumAlone()
    {
        Lights lights = new();

        lights.MinimumBrightness = 30;

        Assert.AreEqual((ushort)30, lights.MinimumBrightness);
        Assert.AreEqual((ushort)100, lights.MaximumBrightness);
    }

    [TestMethod]
    public void CreateDeviceAppliesTheGivenArguments()
    {
        DeviceRegistry registry = new();

        Lights? lights = LightsManager.CreateDevice(
            new CreateLightsArgs(20, 80, 1, 2, 3), registry);

        Assert.IsNotNull(lights);
        Assert.AreEqual((ushort)20, lights.MinimumBrightness);
        Assert.AreEqual((ushort)80, lights.MaximumBrightness);
        Assert.AreEqual((byte)1, lights.Red);
        Assert.AreEqual((byte)2, lights.Green);
        Assert.AreEqual((byte)3, lights.Blue);
        Assert.AreSame(lights, LightsManager.GetDevice(lights.Guid, registry));
    }

    [TestMethod]
    public void CreateDeviceKeepsDefaultsForMissingArguments()
    {
        DeviceRegistry registry = new();

        Lights? lights = LightsManager.CreateDevice(
            new CreateLightsArgs(null, null, null, null, null), registry);

        Assert.IsNotNull(lights);
        Assert.AreEqual((ushort)10, lights.MinimumBrightness);
        Assert.AreEqual((ushort)100, lights.MaximumBrightness);
        Assert.AreEqual((byte)255, lights.Red);
    }

    [TestMethod]
    public void RemoveDeviceByGuidRemovesItOnceAndThenFails()
    {
        DeviceRegistry registry = new();
        Lights lights = LightsManager.CreateDevice(
            new CreateLightsArgs(null, null, null, null, null), registry)!;

        bool first = LightsManager.RemoveDevice(lights.Guid, registry);
        bool second = LightsManager.RemoveDevice(lights.Guid, registry);

        Assert.IsTrue(first);
        Assert.IsFalse(second);
        Assert.IsNull(LightsManager.GetDevice(lights.Guid, registry));
    }

    [TestMethod]
    public void RemoveDeviceWithAnUnknownGuidReturnsFalse()
    {
        DeviceRegistry registry = new();

        Assert.IsFalse(LightsManager.RemoveDevice(Guid.NewGuid(), registry));
    }

    [TestMethod]
    public void RemoveDeviceByGuidIgnoresDevicesOfAnotherType()
    {
        DeviceRegistry registry = new();
        HelloDevice hello = HelloDeviceManager.CreateDevice(new(), registry)!;

        bool removed = LightsManager.RemoveDevice(hello.Guid, registry);

        Assert.IsFalse(removed);
        Assert.IsNotNull(registry.GetDevice(hello.Guid));
    }

    [TestMethod]
    public void HelloDeviceRemoveByGuidWorksOnceAndUnknownGuidFails()
    {
        DeviceRegistry registry = new();
        HelloDevice hello = HelloDeviceManager.CreateDevice(new(), registry)!;

        Assert.IsTrue(HelloDeviceManager.RemoveDevice(hello.Guid, registry));
        Assert.IsFalse(HelloDeviceManager.RemoveDevice(hello.Guid, registry));
        Assert.IsFalse(HelloDeviceManager.RemoveDevice(Guid.NewGuid(), registry));
    }

    [TestMethod]
    public void RemovingADeviceBumpsTheRegistryVersion()
    {
        DeviceRegistry registry = new();
        Lights lights = LightsManager.CreateDevice(
            new CreateLightsArgs(null, null, null, null, null), registry)!;
        int before = registry.Version;

        LightsManager.RemoveDevice(lights.Guid, registry);

        Assert.AreEqual(before + 1, registry.Version);
    }
}
