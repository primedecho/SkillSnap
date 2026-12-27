using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using SkillSnap.Api.Data;

namespace SkillSnap.Tests;

internal sealed class SkillSnapApiFactory : WebApplicationFactory<Program>
{
    private readonly string _databasePath = Path.Combine(
        Path.GetTempPath(),
        $"skillsnap-api-tests-{Guid.NewGuid():N}.db");

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Development");
        builder.UseSetting("ConnectionStrings:SkillSnap", $"Data Source={_databasePath}");
    }

    public async Task SeedAsync()
    {
        using IServiceScope scope = Services.CreateScope();
        SkillSnapContext context = scope.ServiceProvider.GetRequiredService<SkillSnapContext>();
        await context.Database.MigrateAsync();
        DatabaseSeeder.Seed(context);
    }

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);
        SqliteConnection.ClearAllPools();
        if (File.Exists(_databasePath))
        {
            File.Delete(_databasePath);
        }
    }
}
