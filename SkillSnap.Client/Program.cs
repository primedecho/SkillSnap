using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.AspNetCore.Components.WebAssembly.Hosting;
using SkillSnap.Client;
using SkillSnap.Client.Auth;
using SkillSnap.Client.Services;

var builder = WebAssemblyHostBuilder.CreateDefault(args);
builder.RootComponents.Add<App>("#app");
builder.RootComponents.Add<HeadOutlet>("head::after");

bool clientUsesHttps = builder.HostEnvironment.BaseAddress.StartsWith("https://", StringComparison.OrdinalIgnoreCase);
string? apiBaseUrl = clientUsesHttps
    ? builder.Configuration["ApiBaseUrlHttps"] ?? builder.Configuration["ApiBaseUrl"]
    : builder.Configuration["ApiBaseUrl"];

if (string.IsNullOrWhiteSpace(apiBaseUrl))
{
    throw new InvalidOperationException("The SkillSnap API base URL is missing from application settings.");
}

builder.Services.AddAuthorizationCore();
builder.Services.AddSingleton<UserSessionService>();
builder.Services.AddSingleton<ApiRequestCounter>();
builder.Services.AddSingleton<CustomAuthenticationStateProvider>();
builder.Services.AddSingleton<AuthenticationStateProvider>(provider =>
    provider.GetRequiredService<CustomAuthenticationStateProvider>());
builder.Services.AddScoped<AuthService>();
builder.Services.AddTransient<ApiAuthorizationHandler>();
builder.Services.AddHttpClient("SkillSnapApi", client =>
{
    client.BaseAddress = new Uri(apiBaseUrl);
    client.Timeout = TimeSpan.FromSeconds(10);
}).AddHttpMessageHandler<ApiAuthorizationHandler>();
builder.Services.AddSingleton<SkillSnapApiClient>();
builder.Services.AddSingleton<ProjectService>();
builder.Services.AddSingleton<SkillService>();
builder.Services.AddSingleton<ProfileService>();
builder.Services.AddSingleton<PortfolioStateService>();

await builder.Build().RunAsync();
