using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using SkillSnap.Api.Contracts;

namespace SkillSnap.Tests;

internal static class AuthTestClient
{
    public static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true
    };

    public static async Task<AuthResponse> RegisterAsync(
        HttpClient client,
        string email,
        string displayName,
        string password = "Portfolio1!")
    {
        HttpResponseMessage response = await client.PostAsJsonAsync("/api/auth/register", new RegisterRequest
        {
            Email = email,
            Password = password,
            DisplayName = displayName
        });

        response.EnsureSuccessStatusCode();
        AuthResponse? auth = await response.Content.ReadFromJsonAsync<AuthResponse>(JsonOptions);
        Assert.That(auth, Is.Not.Null);
        return auth!;
    }

    public static async Task<AuthResponse> LoginAsync(HttpClient client, string email, string password = "Portfolio1!")
    {
        HttpResponseMessage response = await client.PostAsJsonAsync("/api/auth/login", new LoginRequest
        {
            Email = email,
            Password = password
        });

        response.EnsureSuccessStatusCode();
        AuthResponse? auth = await response.Content.ReadFromJsonAsync<AuthResponse>(JsonOptions);
        Assert.That(auth, Is.Not.Null);
        return auth!;
    }

    public static async Task<AuthResponse> BootstrapAdminAsync(
        HttpClient client,
        string email = "admin@skillsnap.test",
        string displayName = "SkillSnap Admin")
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, "/api/auth/bootstrap-admin")
        {
            Content = JsonContent.Create(new BootstrapAdminRequest
            {
                Email = email,
                Password = "Portfolio1!",
                DisplayName = displayName
            })
        };
        request.Headers.Add("X-SkillSnap-Admin-Bootstrap", SkillSnapApiFactory.TestBootstrapKey);

        HttpResponseMessage response = await client.SendAsync(request);
        response.EnsureSuccessStatusCode();
        AuthResponse? auth = await response.Content.ReadFromJsonAsync<AuthResponse>(JsonOptions);
        Assert.That(auth, Is.Not.Null);
        return auth!;
    }

    public static void UseBearer(HttpClient client, string token)
    {
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
    }
}
