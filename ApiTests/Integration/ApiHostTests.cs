using ApiTests.Support;
using Microsoft.Extensions.DependencyInjection;
using SCADAHMI_Project;

namespace ApiTests.Integration;

/// <summary>
/// Test class for the API test host configuration. Keeps the background device
/// poller off so snapshots, versions and sampled values stay deterministic.
/// </summary>
[TestCategory("Integration")]
[TestClass]
public sealed class ApiHostTests : ApiTestBase
{
    /// <summary>
    /// The API test host should not start the one-second device poller.
    /// </summary>
    [TestMethod]
    public void DevicePoller_IsNotRunning()
    {
        // Act
        DevicePoller poller = //Used in assert
            Factory.Services.GetRequiredService<DevicePoller>();

        // Assert
        Assert.IsFalse(poller.IsRunning);
    }
}
