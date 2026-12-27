using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using SkillSnap.Api.Data;

namespace SkillSnap.Tests;

internal sealed class IsolatedSqliteDatabase : IDisposable
{
    private IsolatedSqliteDatabase(string databasePath)
    {
        DatabasePath = databasePath;
        ConnectionString = $"Data Source={databasePath}";
    }

    public string DatabasePath { get; }

    public string ConnectionString { get; }

    public static IsolatedSqliteDatabase Create()
    {
        string databasePath = Path.Combine(Path.GetTempPath(), $"skillsnap-tests-{Guid.NewGuid():N}.db");
        var database = new IsolatedSqliteDatabase(databasePath);
        using SkillSnapContext context = database.CreateContext();
        context.Database.Migrate();
        return database;
    }

    public SkillSnapContext CreateContext()
    {
        var options = new DbContextOptionsBuilder<SkillSnapContext>()
            .UseSqlite(ConnectionString)
            .Options;

        return new SkillSnapContext(options);
    }

    public void Dispose()
    {
        SqliteConnection.ClearAllPools();
        if (File.Exists(DatabasePath))
        {
            File.Delete(DatabasePath);
        }
    }
}
