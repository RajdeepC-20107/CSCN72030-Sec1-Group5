namespace UnitTests;

/// <summary>
/// Writes throwaway data files for the tests. Every call uses a unique
/// file name because the tests run in parallel.
/// </summary>
internal static class DataFileTestHelper
{
    /// <summary>
    /// Creates a temp data file holding the lines and returns its path.
    /// </summary>
    public static string WriteFile(params string[] lines)
    {
        string path = NewPath();
        File.WriteAllLines(path, lines);
        return path;
    }

    /// <summary>
    /// Returns a path in the temp folder where no file exists.
    /// </summary>
    public static string NewPath() =>
        Path.Combine(Path.GetTempPath(), $"scadahmi-{Guid.NewGuid():N}.csv");

    /// <summary>
    /// Builds count valid lines whose values are 1.5, 2.5, 3.5, ...
    /// </summary>
    public static string[] ValidLines(int count) =>
        Enumerable.Range(1, count)
            .Select(i => $"2026-11-16T19:00:{i:00},{i}.5,%,Ok")
            .ToArray();
}
