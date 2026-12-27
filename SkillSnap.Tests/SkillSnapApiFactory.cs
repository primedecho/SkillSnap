using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using SkillSnap.Api.Data;

namespace SkillSnap.Tests;

internal sealed class SkillSnapApiFactory : WebApplicationFactory<Program>
{
    public const string TestJwtKey = "SkillSnap-Test-Jwt-Signing-Key-32chars";
    public const string TestBootstrapKey = "SkillSnap-Test-Bootstrap-Key";
    public const string TestIssuer = "SkillSnap";
    public const string TestAudience = "SkillSnap.Client";

    private readonly string _databasePath = Path.Combine(
        Path.GetTempPath(),
        $"skillsnap-api-tests-{Guid.NewGuid():N}.db");
    private readonly int _portfolioCacheSeconds;

    public SkillSnapApiFactory(int portfolioCacheSeconds = 30)
    {
        _portfolioCacheSeconds = portfolioCacheSeconds;
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Development");
        builder.UseSetting("ConnectionStrings:SkillSnap", $"Data Source={_databasePath}");
        builder.UseSetting("Jwt:Key", TestJwtKey);
        builder.UseSetting("Jwt:Issuer", TestIssuer);
        builder.UseSetting("Jwt:Audience", TestAudience);
        builder.UseSetting("Jwt:ExpiresMinutes", "60");
        builder.UseSetting("AdminBootstrap:Key", TestBootstrapKey);
        builder.UseSetting("Cache:PortfolioSeconds", _portfolioCacheSeconds.ToString());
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
