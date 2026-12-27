using System.Net;
using System.Net.Http.Json;
using SkillSnap.Api.Contracts;

namespace SkillSnap.Tests;

public class CachingAndQueryTests
{
    [Test]
    public async Task PublicReads_CacheDtoResponses_AndSkipTheDatabaseOnHit()
    {
        await using SkillSnapApiFactory factory = new();
        await factory.SeedAsync();
        using HttpClient client = factory.CreateClient();

        HttpResponseMessage firstProjects = await client.GetAsync("/api/projects");
        HttpResponseMessage secondProjects = await client.GetAsync("/api/projects");
        HttpResponseMessage firstProfile = await client.GetAsync("/api/profiles/1");
        HttpResponseMessage secondProfile = await client.GetAsync("/api/profiles/1");

        Assert.That(firstProjects.Headers.GetValues("X-SkillSnap-Cache").Single(), Is.EqualTo("MISS"));
        Assert.That(firstProjects.Headers.GetValues("X-SkillSnap-Query-Count").Single(), Is.EqualTo("1"));
        Assert.That(secondProjects.Headers.GetValues("X-SkillSnap-Cache").Single(), Is.EqualTo("HIT"));
        Assert.That(secondProjects.Headers.GetValues("X-SkillSnap-Query-Count").Single(), Is.EqualTo("0"));

        Assert.That(firstProfile.Headers.GetValues("X-SkillSnap-Cache").Single(), Is.EqualTo("MISS"));
        Assert.That(secondProfile.Headers.GetValues("X-SkillSnap-Cache").Single(), Is.EqualTo("HIT"));
        Assert.That(secondProfile.Headers.GetValues("X-SkillSnap-Query-Count").Single(), Is.EqualTo("0"));
        Assert.That(secondProfile.Headers.Contains("X-SkillSnap-Duration-Ms"), Is.True);
    }

    [Test]
    public async Task FilteredRequests_UseSeparateCacheKeys()
    {
        await using SkillSnapApiFactory factory = new();
        await factory.SeedAsync();
        using HttpClient client = factory.CreateClient();

        ProjectResponse[]? allProjects = await (await client.GetAsync("/api/projects"))
            .Content.ReadFromJsonAsync<ProjectResponse[]>(AuthTestClient.JsonOptions);
        ProjectResponse[]? profileProjects = await (await client.GetAsync("/api/projects?portfolioUserId=1"))
            .Content.ReadFromJsonAsync<ProjectResponse[]>(AuthTestClient.JsonOptions);
        SkillResponse[]? advancedSkills = await (await client.GetAsync("/api/skills?portfolioUserId=1&level=Advanced"))
            .Content.ReadFromJsonAsync<SkillResponse[]>(AuthTestClient.JsonOptions);
        HttpResponseMessage cachedFilter = await client.GetAsync("/api/projects?portfolioUserId=1");
        HttpResponseMessage otherProfile = await client.GetAsync("/api/profiles/2");

        Assert.That(allProjects, Is.Not.Null);
        Assert.That(profileProjects, Is.Not.Null);
        Assert.That(profileProjects!, Has.Length.LessThan(allProjects!.Length));
        Assert.That(profileProjects.All(project => project.PortfolioUserId == 1), Is.True);
        Assert.That(advancedSkills, Is.Not.Null);
        Assert.That(advancedSkills!.All(skill => skill.PortfolioUserId == 1 && skill.Level == "Advanced"), Is.True);
        Assert.That(cachedFilter.Headers.GetValues("X-SkillSnap-Cache").Single(), Is.EqualTo("HIT"));
        Assert.That(otherProfile.Headers.GetValues("X-SkillSnap-Cache").Single(), Is.EqualTo("MISS"));
    }

    [Test]
    public async Task Writes_InvalidateCachedPublicReads()
    {
        await using SkillSnapApiFactory factory = new();
        await factory.SeedAsync();
        using HttpClient client = factory.CreateClient();
        await client.GetAsync("/api/projects");
        await client.GetAsync("/api/profiles/1");

        AuthResponse owner = await AuthTestClient.RegisterAsync(client, "cache.owner@skillsnap.test", "Cache Owner");
        AuthTestClient.UseBearer(client, owner.Token);
        HttpResponseMessage created = await client.PostAsJsonAsync("/api/projects", new CreateProjectRequest
        {
            Title = "Cached Write",
            Description = "Creating this project must invalidate the public project cache.",
            ImageUrl = "https://example.com/images/cached-write.png",
            PortfolioUserId = owner.PortfolioUserId!.Value
        });
        Assert.That(created.StatusCode, Is.EqualTo(HttpStatusCode.Created));

        client.DefaultRequestHeaders.Authorization = null;
        HttpResponseMessage afterCreate = await client.GetAsync("/api/projects");
        ProjectResponse[]? projects = await afterCreate.Content.ReadFromJsonAsync<ProjectResponse[]>(AuthTestClient.JsonOptions);

        Assert.That(afterCreate.Headers.GetValues("X-SkillSnap-Cache").Single(), Is.EqualTo("MISS"));
        Assert.That(projects!.Select(project => project.Title), Does.Contain("Cached Write"));

        AuthTestClient.UseBearer(client, owner.Token);
        HttpResponseMessage updated = await client.PutAsJsonAsync($"/api/profiles/{owner.PortfolioUserId}", new UpdateProfileRequest
        {
            Name = "Cache Owner",
            Bio = "Updated biography after a cached profile read.",
            ProfileImageUrl = "https://example.com/images/cache-owner.png"
        });
        Assert.That(updated.StatusCode, Is.EqualTo(HttpStatusCode.OK));

        client.DefaultRequestHeaders.Authorization = null;
        HttpResponseMessage afterUpdate = await client.GetAsync($"/api/profiles/{owner.PortfolioUserId}");
        ProfileResponse? profile = await afterUpdate.Content.ReadFromJsonAsync<ProfileResponse>(AuthTestClient.JsonOptions);
        Assert.That(afterUpdate.Headers.GetValues("X-SkillSnap-Cache").Single(), Is.EqualTo("MISS"));
        Assert.That(profile!.Bio, Is.EqualTo("Updated biography after a cached profile read."));
    }

    [Test]
    public async Task ExpiredCache_ReloadsFromTheDatabase()
    {
        await using SkillSnapApiFactory factory = new(portfolioCacheSeconds: 1);
        await factory.SeedAsync();
        using HttpClient client = factory.CreateClient();

        HttpResponseMessage first = await client.GetAsync("/api/skills");
        HttpResponseMessage cached = await client.GetAsync("/api/skills");
        Assert.That(first.Headers.GetValues("X-SkillSnap-Cache").Single(), Is.EqualTo("MISS"));
        Assert.That(cached.Headers.GetValues("X-SkillSnap-Cache").Single(), Is.EqualTo("HIT"));

        await Task.Delay(1200);

        HttpResponseMessage expired = await client.GetAsync("/api/skills");
        Assert.That(expired.Headers.GetValues("X-SkillSnap-Cache").Single(), Is.EqualTo("MISS"));
        Assert.That(expired.Headers.GetValues("X-SkillSnap-Query-Count").Single(), Is.EqualTo("1"));
    }

    [Test]
    public async Task AuthenticationEndpoints_AreNotCached()
    {
        await using SkillSnapApiFactory factory = new();
        using HttpClient client = factory.CreateClient();
        await AuthTestClient.RegisterAsync(client, "cache.login@skillsnap.test", "Cache Login");

        HttpResponseMessage login = await client.PostAsJsonAsync("/api/auth/login", new LoginRequest
        {
            Email = "cache.login@skillsnap.test",
            Password = "Portfolio1!"
        });

        Assert.That(login.StatusCode, Is.EqualTo(HttpStatusCode.OK));
        Assert.That(login.Headers.GetValues("X-SkillSnap-Cache").Single(), Is.EqualTo("BYPASS"));
        Assert.That(int.Parse(login.Headers.GetValues("X-SkillSnap-Query-Count").Single()), Is.GreaterThan(0));
    }
}
