using ApiTests.Support;
using Microsoft.EntityFrameworkCore;
using SCADAHMI_API.Data;

namespace ApiTests.Integration;

/// <summary>
/// Test class for the hand-written SQLite migrations. Checks the migration IDs
/// applied at host startup, the resulting event-table columns, and that a
/// CommandEvent survives a write/read round trip.
/// </summary>
[TestCategory("Integration")]
[TestClass]
public sealed class MigrationTests : ApiTestBase
{
    /// <summary>
    /// Starting from a fresh database where migrations are applied at startup
    /// should apply the expected migrations in order with none pending.
    /// </summary>
    [TestMethod]
    public async Task FreshDatabase_AppliesEveryMigrationInOrder()
    {
        // Arrange
        // ApiTestBase has already created a host over a fresh temporary database.

        // Act
        List<string> applied = await WithDbAsync(async db => //Used in assert
            (await db.Database.GetAppliedMigrationsAsync()).ToList());
        IEnumerable<string> pending = //Used in assert
            await WithDbAsync(db => db.Database.GetPendingMigrationsAsync());

        // Assert
        // All three migrations were applied in order.
        CollectionAssert.AreEqual(GetExpectedMigrations(), applied);

        // No migrations remain pending.
        Assert.IsEmpty(pending.ToList());
    }

    /// <summary>
    /// Applying migrations a second time where they are already applied should
    /// leave the applied migration list unchanged.
    /// </summary>
    [TestMethod]
    public async Task MigrateAgain_IsIdempotent()
    {
        // Arrange
        // The test host already applied the migrations at startup.

        // Act
        await WithDbAsync(async db =>
        {
            await db.Database.MigrateAsync();
            return true;
        });
        List<string> applied = await WithDbAsync(async db => //Used in assert
            (await db.Database.GetAppliedMigrationsAsync()).ToList());

        // Assert
        CollectionAssert.AreEqual(GetExpectedMigrations(), applied);
    }

    /// <summary>
    /// Reading the CommandEvents schema should show VersionChanged in place
    /// of the removed Changed column.
    /// </summary>
    [TestMethod]
    public async Task CommandEvents_HasVersionChangedAndNoChangedColumn()
    {
        // Arrange
        const string tableName = "CommandEvents";

        // Act
        List<string> columns = await ReadColumnNamesAsync(tableName); //Used in assert

        // Assert
        CollectionAssert.Contains(columns, "VersionChanged");
        CollectionAssert.DoesNotContain(columns, "Changed");
        CollectionAssert.Contains(columns, "CommandType");
        CollectionAssert.Contains(columns, "ArgsJson");
        CollectionAssert.Contains(columns, "Version");
        CollectionAssert.Contains(columns, "OccurredAt");
    }

    /// <summary>
    /// Reading the ApiEvents schema should show all nine expected log columns.
    /// </summary>
    [TestMethod]
    public async Task ApiEvents_HasTheExpectedColumns()
    {
        // Arrange
        const string tableName = "ApiEvents";

        // Act
        List<string> columns = await ReadColumnNamesAsync(tableName); //Used in assert

        // Assert
        CollectionAssert.Contains(columns, "RequestId");
        CollectionAssert.Contains(columns, "RequestType");
        CollectionAssert.Contains(columns, "RequestJson");
        CollectionAssert.Contains(columns, "ResponseJson");
        CollectionAssert.Contains(columns, "Success");
        CollectionAssert.Contains(columns, "StatusCode");
        CollectionAssert.Contains(columns, "Error");
        CollectionAssert.Contains(columns, "Version");
        CollectionAssert.Contains(columns, "OccurredAt");
    }

    /// <summary>
    /// Saving a CommandEvent where VersionChanged is true should reload the
    /// same flag, command type, and version.
    /// </summary>
    [TestMethod]
    public async Task CommandEvent_RoundTripsThroughTheVersionChangedColumn()
    {
        // Arrange
        const string expectedCommandType = "RenameDeviceCommand";
        const int expectedVersion = 4;
        const bool expectedVersionChanged = true;
        CommandEvent saved = new()
        {
            OccurredAt = DateTimeOffset.UtcNow,
            CommandType = expectedCommandType,
            ArgsJson = """{"deviceNames":{}}""",
            Version = expectedVersion,
            VersionChanged = expectedVersionChanged
        };

        // Act
        await WithDbAsync(async db =>
        {
            db.CommandEvents.Add(saved);
            await db.SaveChangesAsync();
            return true;
        });
        CommandEvent reloaded = await WithDbAsync(db => //Used in assert
            db.CommandEvents.AsNoTracking().SingleAsync());

        // Assert
        Assert.AreEqual(expectedVersionChanged, reloaded.VersionChanged);
        Assert.AreEqual(expectedCommandType, reloaded.CommandType);
        Assert.AreEqual(expectedVersion, reloaded.Version);
    }

    /// <summary>
    /// Returns the exact migration IDs the API must apply in order at startup.
    /// Used by FreshDatabase_AppliesEveryMigrationInOrder() and
    /// MigrateAgain_IsIdempotent().
    /// </summary>
    /// <returns>The expected migration IDs in application order.</returns>
    private static string[] GetExpectedMigrations() =>
    [
        "20261119223401_InitialCreate",
        "20261130184708_AddEventLogging",
        "20261130192000_RenameCommandEventChanged"
    ];

    /// <summary>
    /// Reads the column names of a SQLite table via PRAGMA table_info.
    /// Used by CommandEvents_HasVersionChangedAndNoChangedColumn() and
    /// ApiEvents_HasTheExpectedColumns().
    /// </summary>
    /// <param name="table">The table whose columns should be read.</param>
    /// <returns>The column names in schema order.</returns>
    private Task<List<string>> ReadColumnNamesAsync(string table) =>
        WithDbAsync(async db =>
        {
            await db.Database.OpenConnectionAsync();
            try
            {
                await using var command = db.Database.GetDbConnection().CreateCommand();
                command.CommandText = $"PRAGMA table_info('{table}');";

                await using var reader = await command.ExecuteReaderAsync();
                List<string> columns = [];
                while (await reader.ReadAsync())
                {
                    columns.Add(reader.GetString(1));
                }

                return columns;
            }
            finally
            {
                await db.Database.CloseConnectionAsync();
            }
        });
}
