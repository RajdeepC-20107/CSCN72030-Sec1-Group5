namespace UnitTests;

using SCADAHMI_Project;

/// <summary>
/// Test class for the standard speaker placements.
/// </summary>
[TestCategory("Unit")]
[TestClass]
public sealed class SpeakerPlacementsTests
{
    /// <summary>
    /// The standard layout should hold four placements, each with its own
    /// name, position and data file.
    /// </summary>
    [TestMethod]
    public void EveryStandardPlacementIsDistinct()
    {
        // Arrange
        int expectedCount = 4;

        // Act
        IReadOnlyList<SpeakerPlacement> all = SpeakerPlacements.All;

        // Assert
        Assert.HasCount(expectedCount, all);
        Assert.HasCount(expectedCount, all.Select(p => p.Name).Distinct().ToList());
        Assert.HasCount(expectedCount, all.Select(p => p.Position).Distinct().ToList());
        Assert.HasCount(expectedCount, all.Select(p => p.DataFileName).Distinct().ToList());
    }

    /// <summary>
    /// Every standard placement should point at a data file that exists.
    /// </summary>
    [TestMethod]
    public void EveryStandardPlacementHasABundledDataFile()
    {
        // Arrange and Act
        List<string> paths = SpeakerPlacements.All.Select(DataFilePaths.StereoSpeaker).ToList();

        // Assert
        foreach (string path in paths)
        {
            Assert.IsTrue(File.Exists(path), path);
        }
    }

    /// <summary>
    /// A placement should be found by name whatever the case or the spaces
    /// around the name.
    /// </summary>
    [TestMethod]
    public void ANameIsFoundIgnoringCaseAndSpaces()
    {
        // Arrange
        SpeakerPlacement expectedPlacement = SpeakerPlacements.Surround;

        // Act
        bool found = SpeakerPlacements.TryGetByName("  sURROUND ", out SpeakerPlacement placement);

        // Assert
        Assert.IsTrue(found);
        Assert.AreEqual(expectedPlacement, placement);
    }

    /// <summary>
    /// An unknown, empty or missing name should not be found.
    /// </summary>
    [TestMethod]
    public void UnknownNamesAreNotFound()
    {
        // Arrange
        string?[] names = ["Ceiling", "", null, "2"];

        // Act
        List<bool> results = names.Select(n => SpeakerPlacements.TryGetByName(n, out _)).ToList();

        // Assert
        Assert.IsFalse(results.Any(r => r));
    }
}
