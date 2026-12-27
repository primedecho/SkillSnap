using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using SkillSnap.Api.Contracts;

namespace SkillSnap.Tests;

public class ApiEndpointTests
{
    private static readonly JsonSerializerOptions JsonOptions = AuthTestClient.JsonOptions;

    [Test]
    public async Task GetProjects_ReturnsSeededProjects()
    {
        await using SkillSnapApiFactory factory = new();
        await factory.SeedAsync();
        using HttpClient client = factory.CreateClient();

        HttpResponseMessage response = await client.GetAsync("/api/projects");
        ProjectResponse[]? projects = await response.Content.ReadFromJsonAsync<ProjectResponse[]>(JsonOptions);

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));
        Assert.That(projects, Is.Not.Null);
        Assert.That(projects!, Has.Length.EqualTo(5));
        Assert.That(projects.Select(project => project.Title), Does.Contain("Harbor Board"));
        Assert.That(projects.All(project => project.PortfolioUserId > 0), Is.True);
    }

    [Test]
    public async Task PostProject_CreatesProject_AndRejectsUnsafeUrls()
    {
        await using SkillSnapApiFactory factory = new();
        await factory.SeedAsync();
        using HttpClient client = factory.CreateClient();
        AuthResponse owner = await AuthTestClient.RegisterAsync(client, "maya.owner@skillsnap.test", "Maya Owner");
        AuthTestClient.UseBearer(client, owner.Token);

        HttpResponseMessage created = await client.PostAsJsonAsync("/api/projects", new CreateProjectRequest
        {
            Title = "Northwind Atlas",
            Description = "A documentation site that turns API notes into searchable guides.",
            ImageUrl = "https://example.com/images/northwind-atlas.png",
            PortfolioUserId = owner.PortfolioUserId!.Value
        });

        ProjectResponse? project = await created.Content.ReadFromJsonAsync<ProjectResponse>(JsonOptions);

        Assert.That(created.StatusCode, Is.EqualTo(HttpStatusCode.Created));
        Assert.That(project, Is.Not.Null);
        Assert.That(project!.Title, Is.EqualTo("Northwind Atlas"));
        Assert.That(project.PortfolioUserId, Is.EqualTo(owner.PortfolioUserId));
        Assert.That(created.Headers.Location?.ToString(), Does.Contain($"/api/projects/{project.Id}"));

        HttpResponseMessage unsafeUrl = await client.PostAsJsonAsync("/api/projects", new CreateProjectRequest
        {
            Title = "Unsafe Link",
            Description = "This project should be rejected because the image URL is unsafe.",
            ImageUrl = "javascript:alert(1)",
            PortfolioUserId = owner.PortfolioUserId!.Value
        });

        Assert.That(unsafeUrl.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest));

        HttpResponseMessage missingUser = await client.PostAsJsonAsync("/api/projects", new CreateProjectRequest
        {
            Title = "Orphan Project",
            Description = "This project should be rejected because the portfolio does not exist.",
            ImageUrl = "https://example.com/images/orphan.png",
            PortfolioUserId = 999
        });

        Assert.That(missingUser.StatusCode, Is.EqualTo(HttpStatusCode.Forbidden));
    }

    [Test]
    public async Task GetSkills_ReturnsSeededSkills()
    {
        await using SkillSnapApiFactory factory = new();
        await factory.SeedAsync();
        using HttpClient client = factory.CreateClient();

        HttpResponseMessage response = await client.GetAsync("/api/skills");
        SkillResponse[]? skills = await response.Content.ReadFromJsonAsync<SkillResponse[]>(JsonOptions);

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));
        Assert.That(skills, Is.Not.Null);
        Assert.That(skills!, Has.Length.EqualTo(9));
        Assert.That(skills.Select(skill => skill.Name), Does.Contain("Blazor"));
    }

    [Test]
    public async Task PostSkill_CreatesSkill_AndRejectsInvalidLevel()
    {
        await using SkillSnapApiFactory factory = new();
        await factory.SeedAsync();
        using HttpClient client = factory.CreateClient();
        AuthResponse owner = await AuthTestClient.RegisterAsync(client, "skill.owner@skillsnap.test", "Skill Owner");
        AuthTestClient.UseBearer(client, owner.Token);

        HttpResponseMessage created = await client.PostAsJsonAsync("/api/skills", new CreateSkillRequest
        {
            Name = "ASP.NET Core",
            Level = "advanced",
            PortfolioUserId = owner.PortfolioUserId!.Value
        });

        SkillResponse? skill = await created.Content.ReadFromJsonAsync<SkillResponse>(JsonOptions);

        Assert.That(created.StatusCode, Is.EqualTo(HttpStatusCode.Created));
        Assert.That(skill, Is.Not.Null);
        Assert.That(skill!.Name, Is.EqualTo("ASP.NET Core"));
        Assert.That(skill.Level, Is.EqualTo("Advanced"));

        HttpResponseMessage invalidLevel = await client.PostAsJsonAsync("/api/skills", new CreateSkillRequest
        {
            Name = "Kubernetes",
            Level = "Wizard",
            PortfolioUserId = owner.PortfolioUserId!.Value
        });

        Assert.That(invalidLevel.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest));
    }

    [Test]
    public async Task GetProfile_ReturnsPublicProfileWithProjectsAndSkills()
    {
        await using SkillSnapApiFactory factory = new();
        await factory.SeedAsync();
        using HttpClient client = factory.CreateClient();

        HttpResponseMessage response = await client.GetAsync("/api/profiles/1");
        string json = await response.Content.ReadAsStringAsync();
        ProfileResponse? profile = JsonSerializer.Deserialize<ProfileResponse>(json, JsonOptions);

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));
        Assert.That(profile, Is.Not.Null);
        Assert.That(profile!.Name, Is.EqualTo("Maya Chen"));
        Assert.That(profile.Projects, Has.Count.EqualTo(2));
        Assert.That(profile.Skills, Has.Count.EqualTo(3));
        Assert.That(json, Does.Not.Contain("\"portfolioUser\":"));
        Assert.That(json, Does.Not.Contain("$id"));

        HttpResponseMessage missing = await client.GetAsync("/api/profiles/999");
        Assert.That(missing.StatusCode, Is.EqualTo(HttpStatusCode.NotFound));
    }

    [Test]
    public async Task Cors_AllowsConfiguredClientOrigin_AndRejectsOthers()
    {
        await using SkillSnapApiFactory factory = new();
        using HttpClient client = factory.CreateClient();

        using var allowed = new HttpRequestMessage(HttpMethod.Get, "/api/projects");
        allowed.Headers.Add("Origin", "http://localhost:5211");
        HttpResponseMessage allowedResponse = await client.SendAsync(allowed);

        Assert.That(allowedResponse.Headers.GetValues("Access-Control-Allow-Origin"), Does.Contain("http://localhost:5211"));

        using var blocked = new HttpRequestMessage(HttpMethod.Get, "/api/projects");
        blocked.Headers.Add("Origin", "http://localhost:9999");
        HttpResponseMessage blockedResponse = await client.SendAsync(blocked);

        Assert.That(blockedResponse.Headers.Contains("Access-Control-Allow-Origin"), Is.False);
    }
}
