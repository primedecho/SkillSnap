using Microsoft.EntityFrameworkCore;
using SkillSnap.Api.Data;

var builder = WebApplication.CreateBuilder(args);

string connectionString = builder.Configuration.GetConnectionString("SkillSnap")
    ?? "Data Source=App_Data/skillsnap.db";

EnsureSqliteDirectoryExists(connectionString);

string[] clientOrigins = builder.Configuration
    .GetSection("Cors:ClientOrigins")
    .Get<string[]>() ?? [];

builder.Services.AddControllers(options =>
{
    options.Conventions.Add(new DevelopmentOnlyControllerConvention(builder.Environment));
});
builder.Services.AddOpenApi();
builder.Services.AddDbContext<SkillSnapContext>(options => options.UseSqlite(connectionString));
builder.Services.AddCors(options =>
{
    options.AddPolicy("SkillSnapClient", policy =>
    {
        if (clientOrigins.Length == 0)
        {
            return;
        }

        policy.WithOrigins(clientOrigins)
            .AllowAnyHeader()
            .AllowAnyMethod();
    });
});

var app = builder.Build();

using (IServiceScope scope = app.Services.CreateScope())
{
    SkillSnapContext context = scope.ServiceProvider.GetRequiredService<SkillSnapContext>();
    context.Database.Migrate();
}

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
    app.UseSwaggerUI(options =>
    {
        options.SwaggerEndpoint("/openapi/v1.json", "SkillSnap API v1");
    });
}

app.UseHttpsRedirection();
app.UseCors("SkillSnapClient");
app.UseAuthorization();
app.MapControllers();

app.Run();

static void EnsureSqliteDirectoryExists(string connectionString)
{
    const string prefix = "Data Source=";
    if (!connectionString.StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
    {
        return;
    }

    string dataSource = connectionString[prefix.Length..].Trim();
    string? directory = Path.GetDirectoryName(dataSource);
    if (!string.IsNullOrWhiteSpace(directory))
    {
        Directory.CreateDirectory(directory);
    }
}

public partial class Program;
