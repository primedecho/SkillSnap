using System.IdentityModel.Tokens.Jwt;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Security.Claims;
using System.Text;
using Microsoft.IdentityModel.Tokens;
using SkillSnap.Api.Auth;
using SkillSnap.Api.Contracts;

namespace SkillSnap.Tests;

public class AuthAndAuthorizationTests
{
    [Test]
    public async Task Register_CreatesUserRoleAndLinkedPortfolio()
    {
        await using SkillSnapApiFactory factory = new();
        using HttpClient client = factory.CreateClient();

        HttpResponseMessage response = await client.PostAsJsonAsync("/api/auth/register", new RegisterRequest
        {
            Email = "nora@skillsnap.test",
            Password = "Portfolio1!",
            DisplayName = "Nora Blake"
        });
        AuthResponse? auth = await response.Content.ReadFromJsonAsync<AuthResponse>(AuthTestClient.JsonOptions);

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.Created));
        Assert.That(auth, Is.Not.Null);
        Assert.That(auth!.Token, Is.Not.Empty);
        Assert.That(auth.Roles, Does.Contain(AppRoles.User));
        Assert.That(auth.Roles, Does.Not.Contain(AppRoles.Admin));
        Assert.That(auth.PortfolioUserId, Is.Not.Null);

        HttpResponseMessage profileResponse = await client.GetAsync($"/api/profiles/{auth.PortfolioUserId}");
        ProfileResponse? profile = await profileResponse.Content.ReadFromJsonAsync<ProfileResponse>(AuthTestClient.JsonOptions);

        Assert.That(profileResponse.StatusCode, Is.EqualTo(HttpStatusCode.OK));
        Assert.That(profile!.Name, Is.EqualTo("Nora Blake"));
    }

    [Test]
    public async Task Register_RejectsWeakPassword()
    {
        await using SkillSnapApiFactory factory = new();
        using HttpClient client = factory.CreateClient();

        HttpResponseMessage response = await client.PostAsJsonAsync("/api/auth/register", new RegisterRequest
        {
            Email = "weak@skillsnap.test",
            Password = "password",
            DisplayName = "Weak Password"
        });

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest));
    }

    [Test]
    public async Task Login_SucceedsWithValidCredentials_AndRejectsInvalidOnes()
    {
        await using SkillSnapApiFactory factory = new();
        using HttpClient client = factory.CreateClient();
        await AuthTestClient.RegisterAsync(client, "login@skillsnap.test", "Login User");

        HttpResponseMessage success = await client.PostAsJsonAsync("/api/auth/login", new LoginRequest
        {
            Email = "login@skillsnap.test",
            Password = "Portfolio1!"
        });
        AuthResponse? auth = await success.Content.ReadFromJsonAsync<AuthResponse>(AuthTestClient.JsonOptions);

        Assert.That(success.StatusCode, Is.EqualTo(HttpStatusCode.OK));
        Assert.That(auth!.Token, Is.Not.Empty);
        Assert.That(auth.Roles, Does.Contain(AppRoles.User));

        HttpResponseMessage invalid = await client.PostAsJsonAsync("/api/auth/login", new LoginRequest
        {
            Email = "login@skillsnap.test",
            Password = "WrongPassword1!"
        });

        Assert.That(invalid.StatusCode, Is.EqualTo(HttpStatusCode.Unauthorized));
    }

    [Test]
    public async Task Login_LocksAccountAfterRepeatedFailures()
    {
        await using SkillSnapApiFactory factory = new();
        using HttpClient client = factory.CreateClient();
        await AuthTestClient.RegisterAsync(client, "lockout@skillsnap.test", "Lockout User");

        HttpStatusCode lastFailure = HttpStatusCode.OK;
        for (int attempt = 0; attempt < 5; attempt++)
        {
            HttpResponseMessage failed = await client.PostAsJsonAsync("/api/auth/login", new LoginRequest
            {
                Email = "lockout@skillsnap.test",
                Password = "WrongPassword1!"
            });
            lastFailure = failed.StatusCode;
        }

        HttpResponseMessage locked = await client.PostAsJsonAsync("/api/auth/login", new LoginRequest
        {
            Email = "lockout@skillsnap.test",
            Password = "Portfolio1!"
        });
        string body = await locked.Content.ReadAsStringAsync();

        Assert.That(lastFailure, Is.EqualTo(HttpStatusCode.Unauthorized));
        Assert.That(locked.StatusCode, Is.EqualTo(HttpStatusCode.Unauthorized));
        Assert.That(body, Does.Contain("locked").IgnoreCase);
    }

    [Test]
    public async Task PublicReads_RemainAnonymous_AndWritesRequireAuthentication()
    {
        await using SkillSnapApiFactory factory = new();
        await factory.SeedAsync();
        using HttpClient client = factory.CreateClient();

        Assert.That((await client.GetAsync("/api/projects")).StatusCode, Is.EqualTo(HttpStatusCode.OK));
        Assert.That((await client.GetAsync("/api/skills")).StatusCode, Is.EqualTo(HttpStatusCode.OK));
        Assert.That((await client.GetAsync("/api/profiles/1")).StatusCode, Is.EqualTo(HttpStatusCode.OK));

        HttpResponseMessage create = await client.PostAsJsonAsync("/api/projects", new CreateProjectRequest
        {
            Title = "Anonymous Project",
            Description = "Anonymous visitors must not create portfolio projects.",
            ImageUrl = "https://example.com/images/anonymous.png",
            PortfolioUserId = 1
        });

        Assert.That(create.StatusCode, Is.EqualTo(HttpStatusCode.Unauthorized));
    }

    [Test]
    public async Task TokenValidation_RejectsInvalidSignatureIssuerAudienceAndExpiry()
    {
        await using SkillSnapApiFactory factory = new();
        using HttpClient client = factory.CreateClient();
        AuthResponse user = await AuthTestClient.RegisterAsync(client, "token@skillsnap.test", "Token User");

        await AssertUnauthorizedAsync(client, "not-a-jwt", user.PortfolioUserId!.Value);
        await AssertUnauthorizedAsync(
            client,
            CreateToken(SkillSnapApiFactory.TestJwtKey, "OtherIssuer", SkillSnapApiFactory.TestAudience, DateTime.UtcNow.AddMinutes(10)),
            user.PortfolioUserId.Value);
        await AssertUnauthorizedAsync(
            client,
            CreateToken(SkillSnapApiFactory.TestJwtKey, SkillSnapApiFactory.TestIssuer, "OtherAudience", DateTime.UtcNow.AddMinutes(10)),
            user.PortfolioUserId.Value);
        await AssertUnauthorizedAsync(
            client,
            CreateToken("Different-SkillSnap-Test-Signing-Key-99", SkillSnapApiFactory.TestIssuer, SkillSnapApiFactory.TestAudience, DateTime.UtcNow.AddMinutes(10)),
            user.PortfolioUserId.Value);
        await AssertUnauthorizedAsync(
            client,
            CreateToken(SkillSnapApiFactory.TestJwtKey, SkillSnapApiFactory.TestIssuer, SkillSnapApiFactory.TestAudience, DateTime.UtcNow.AddMinutes(-10)),
            user.PortfolioUserId.Value);
    }

    [Test]
    public async Task Ownership_AllowsOwnChanges_AndRejectsSpoofedPortfolioIds()
    {
        await using SkillSnapApiFactory factory = new();
        await factory.SeedAsync();
        using HttpClient client = factory.CreateClient();

        AuthResponse owner = await AuthTestClient.RegisterAsync(client, "owner@skillsnap.test", "Owner User");
        AuthResponse other = await AuthTestClient.RegisterAsync(client, "other@skillsnap.test", "Other User");

        AuthTestClient.UseBearer(client, owner.Token);
        HttpResponseMessage created = await client.PostAsJsonAsync("/api/projects", new CreateProjectRequest
        {
            Title = "Owner Project",
            Description = "A project that belongs to the authenticated owner.",
            ImageUrl = "https://example.com/images/owner.png",
            PortfolioUserId = owner.PortfolioUserId!.Value
        });
        ProjectResponse? project = await created.Content.ReadFromJsonAsync<ProjectResponse>(AuthTestClient.JsonOptions);

        Assert.That(created.StatusCode, Is.EqualTo(HttpStatusCode.Created));

        HttpResponseMessage spoofed = await client.PostAsJsonAsync("/api/projects", new CreateProjectRequest
        {
            Title = "Spoofed Project",
            Description = "Submitting another portfolio id must not prove ownership.",
            ImageUrl = "https://example.com/images/spoofed.png",
            PortfolioUserId = 1
        });
        Assert.That(spoofed.StatusCode, Is.EqualTo(HttpStatusCode.Forbidden));

        HttpResponseMessage updated = await client.PutAsJsonAsync($"/api/projects/{project!.Id}", new UpdateProjectRequest
        {
            Title = "Owner Project Updated",
            Description = "The owner can update a project on their own portfolio.",
            ImageUrl = "https://example.com/images/owner-updated.png"
        });
        Assert.That(updated.StatusCode, Is.EqualTo(HttpStatusCode.OK));

        HttpResponseMessage profileUpdated = await client.PutAsJsonAsync($"/api/profiles/{owner.PortfolioUserId}", new UpdateProfileRequest
        {
            Name = "Owner User",
            Bio = "Updated biography for the authenticated portfolio owner.",
            ProfileImageUrl = "https://example.com/images/owner-profile.png"
        });
        Assert.That(profileUpdated.StatusCode, Is.EqualTo(HttpStatusCode.OK));

        AuthTestClient.UseBearer(client, other.Token);
        HttpResponseMessage foreignUpdate = await client.PutAsJsonAsync($"/api/projects/{project.Id}", new UpdateProjectRequest
        {
            Title = "Hijacked Project",
            Description = "Another user must not update someone else's project.",
            ImageUrl = "https://example.com/images/hijacked.png"
        });
        HttpResponseMessage foreignProfile = await client.PutAsJsonAsync($"/api/profiles/{owner.PortfolioUserId}", new UpdateProfileRequest
        {
            Name = "Hijacked Owner",
            Bio = "Another user must not update someone else's profile.",
            ProfileImageUrl = "https://example.com/images/hijacked-profile.png"
        });
        HttpResponseMessage foreignDelete = await client.DeleteAsync($"/api/projects/{project.Id}");

        Assert.That(foreignUpdate.StatusCode, Is.EqualTo(HttpStatusCode.Forbidden));
        Assert.That(foreignProfile.StatusCode, Is.EqualTo(HttpStatusCode.Forbidden));
        Assert.That(foreignDelete.StatusCode, Is.EqualTo(HttpStatusCode.Forbidden));
    }

    [Test]
    public async Task Admin_CanManageAnotherUsersPortfolio_AndSeedRequiresAdmin()
    {
        await using SkillSnapApiFactory factory = new();
        using HttpClient client = factory.CreateClient();

        HttpResponseMessage anonymousSeed = await client.PostAsync("/api/seed", content: null);
        Assert.That(anonymousSeed.StatusCode, Is.EqualTo(HttpStatusCode.Unauthorized));

        AuthResponse user = await AuthTestClient.RegisterAsync(client, "member@skillsnap.test", "Member User");
        AuthTestClient.UseBearer(client, user.Token);
        HttpResponseMessage userSeed = await client.PostAsync("/api/seed", content: null);
        Assert.That(userSeed.StatusCode, Is.EqualTo(HttpStatusCode.Forbidden));

        HttpResponseMessage created = await client.PostAsJsonAsync("/api/skills", new CreateSkillRequest
        {
            Name = "Member Skill",
            Level = "Beginner",
            PortfolioUserId = user.PortfolioUserId!.Value
        });
        SkillResponse? skill = await created.Content.ReadFromJsonAsync<SkillResponse>(AuthTestClient.JsonOptions);
        Assert.That(created.StatusCode, Is.EqualTo(HttpStatusCode.Created));

        AuthResponse admin = await AuthTestClient.BootstrapAdminAsync(client);
        Assert.That(admin.Roles, Does.Contain(AppRoles.Admin));
        AuthTestClient.UseBearer(client, admin.Token);

        HttpResponseMessage adminSeed = await client.PostAsync("/api/seed", content: null);
        Assert.That(adminSeed.StatusCode, Is.EqualTo(HttpStatusCode.OK));

        HttpResponseMessage adminUpdate = await client.PutAsJsonAsync($"/api/skills/{skill!.Id}", new UpdateSkillRequest
        {
            Name = "Member Skill",
            Level = "Expert"
        });
        SkillResponse? updated = await adminUpdate.Content.ReadFromJsonAsync<SkillResponse>(AuthTestClient.JsonOptions);

        Assert.That(adminUpdate.StatusCode, Is.EqualTo(HttpStatusCode.OK));
        Assert.That(updated!.Level, Is.EqualTo("Expert"));
    }

    [Test]
    public async Task BootstrapAdmin_RejectsMissingOrInvalidKey()
    {
        await using SkillSnapApiFactory factory = new();
        using HttpClient client = factory.CreateClient();

        HttpResponseMessage missing = await client.PostAsJsonAsync("/api/auth/bootstrap-admin", new BootstrapAdminRequest
        {
            Email = "admin@skillsnap.test",
            Password = "Portfolio1!",
            DisplayName = "SkillSnap Admin"
        });
        Assert.That(missing.StatusCode, Is.EqualTo(HttpStatusCode.Unauthorized));

        using var invalid = new HttpRequestMessage(HttpMethod.Post, "/api/auth/bootstrap-admin")
        {
            Content = JsonContent.Create(new BootstrapAdminRequest
            {
                Email = "admin@skillsnap.test",
                Password = "Portfolio1!",
                DisplayName = "SkillSnap Admin"
            })
        };
        invalid.Headers.Add("X-SkillSnap-Admin-Bootstrap", "wrong-bootstrap-key");
        HttpResponseMessage invalidResponse = await client.SendAsync(invalid);
        Assert.That(invalidResponse.StatusCode, Is.EqualTo(HttpStatusCode.Unauthorized));
    }

    private static async Task AssertUnauthorizedAsync(HttpClient client, string token, int portfolioUserId)
    {
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        HttpResponseMessage response = await client.PostAsJsonAsync("/api/projects", new CreateProjectRequest
        {
            Title = "Rejected Token",
            Description = "Invalid tokens must not authorize portfolio changes.",
            ImageUrl = "https://example.com/images/rejected.png",
            PortfolioUserId = portfolioUserId
        });
        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.Unauthorized));
    }

    private static string CreateToken(string key, string issuer, string audience, DateTime expires)
    {
        var credentials = new SigningCredentials(
            new SymmetricSecurityKey(Encoding.UTF8.GetBytes(key)),
            SecurityAlgorithms.HmacSha256);
        var token = new JwtSecurityToken(
            issuer,
            audience,
            [new Claim(ClaimTypes.NameIdentifier, Guid.NewGuid().ToString())],
            expires: expires,
            signingCredentials: credentials);
        return new JwtSecurityTokenHandler().WriteToken(token);
    }
}
