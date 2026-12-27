using System.Net;
using System.Net.Http.Json;
using SkillSnap.Api.Contracts;

namespace SkillSnap.Tests;

public class CrudFunctionalityTests
{
    [Test]
    public async Task ProjectsAndSkills_SupportGetByIdUpdateAndDelete()
    {
        await using SkillSnapApiFactory factory = new();
        using HttpClient client = factory.CreateClient();
        AuthResponse owner = await AuthTestClient.RegisterAsync(client, "crud.owner@skillsnap.test", "Crud Owner");
        AuthTestClient.UseBearer(client, owner.Token);

        HttpResponseMessage createdProject = await client.PostAsJsonAsync("/api/projects", new CreateProjectRequest
        {
            Title = "CRUD Board",
            Description = "A project used to verify the complete project CRUD workflow.",
            ImageUrl = "https://example.com/images/crud-board.png",
            PortfolioUserId = owner.PortfolioUserId!.Value
        });
        ProjectResponse? project = await createdProject.Content.ReadFromJsonAsync<ProjectResponse>(AuthTestClient.JsonOptions);
        Assert.That(createdProject.StatusCode, Is.EqualTo(HttpStatusCode.Created));

        HttpResponseMessage createdSkill = await client.PostAsJsonAsync("/api/skills", new CreateSkillRequest
        {
            Name = "CRUD Skill",
            Level = "Intermediate",
            PortfolioUserId = owner.PortfolioUserId.Value
        });
        SkillResponse? skill = await createdSkill.Content.ReadFromJsonAsync<SkillResponse>(AuthTestClient.JsonOptions);
        Assert.That(createdSkill.StatusCode, Is.EqualTo(HttpStatusCode.Created));

        client.DefaultRequestHeaders.Authorization = null;
        HttpResponseMessage getProject = await client.GetAsync($"/api/projects/{project!.Id}");
        HttpResponseMessage getSkill = await client.GetAsync($"/api/skills/{skill!.Id}");
        ProjectResponse? loadedProject = await getProject.Content.ReadFromJsonAsync<ProjectResponse>(AuthTestClient.JsonOptions);
        SkillResponse? loadedSkill = await getSkill.Content.ReadFromJsonAsync<SkillResponse>(AuthTestClient.JsonOptions);

        Assert.That(getProject.StatusCode, Is.EqualTo(HttpStatusCode.OK));
        Assert.That(loadedProject!.Title, Is.EqualTo("CRUD Board"));
        Assert.That(getSkill.StatusCode, Is.EqualTo(HttpStatusCode.OK));
        Assert.That(loadedSkill!.Name, Is.EqualTo("CRUD Skill"));
        Assert.That((await client.GetAsync("/api/projects/999")).StatusCode, Is.EqualTo(HttpStatusCode.NotFound));
        Assert.That((await client.GetAsync("/api/skills/0")).StatusCode, Is.EqualTo(HttpStatusCode.BadRequest));

        AuthTestClient.UseBearer(client, owner.Token);
        HttpResponseMessage updatedProject = await client.PutAsJsonAsync($"/api/projects/{project.Id}", new UpdateProjectRequest
        {
            Title = "CRUD Board Updated",
            Description = "The owner can update this project through the PUT endpoint.",
            ImageUrl = "https://example.com/images/crud-board-updated.png"
        });
        HttpResponseMessage updatedSkill = await client.PutAsJsonAsync($"/api/skills/{skill.Id}", new UpdateSkillRequest
        {
            Name = "CRUD Skill Updated",
            Level = "Expert"
        });
        HttpResponseMessage updatedProfile = await client.PutAsJsonAsync($"/api/profiles/{owner.PortfolioUserId}", new UpdateProfileRequest
        {
            Name = "Crud Owner",
            Bio = "Updated biography after the protected profile edit.",
            ProfileImageUrl = "https://example.com/images/crud-owner.png"
        });

        Assert.That(updatedProject.StatusCode, Is.EqualTo(HttpStatusCode.OK));
        Assert.That(updatedSkill.StatusCode, Is.EqualTo(HttpStatusCode.OK));
        Assert.That(updatedProfile.StatusCode, Is.EqualTo(HttpStatusCode.OK));

        HttpResponseMessage deletedProject = await client.DeleteAsync($"/api/projects/{project.Id}");
        HttpResponseMessage deletedSkill = await client.DeleteAsync($"/api/skills/{skill.Id}");
        Assert.That(deletedProject.StatusCode, Is.EqualTo(HttpStatusCode.NoContent));
        Assert.That(deletedSkill.StatusCode, Is.EqualTo(HttpStatusCode.NoContent));
        Assert.That((await client.GetAsync($"/api/projects/{project.Id}")).StatusCode, Is.EqualTo(HttpStatusCode.NotFound));
        Assert.That((await client.GetAsync($"/api/skills/{skill.Id}")).StatusCode, Is.EqualTo(HttpStatusCode.NotFound));
    }

    [Test]
    public async Task OrdinaryUser_CannotModifyAnotherUsersResourcesByChangingIds()
    {
        await using SkillSnapApiFactory factory = new();
        await factory.SeedAsync();
        using HttpClient client = factory.CreateClient();

        AuthResponse owner = await AuthTestClient.RegisterAsync(client, "crud.victim@skillsnap.test", "Crud Victim");
        AuthResponse attacker = await AuthTestClient.RegisterAsync(client, "crud.attacker@skillsnap.test", "Crud Attacker");

        AuthTestClient.UseBearer(client, owner.Token);
        HttpResponseMessage createdProject = await client.PostAsJsonAsync("/api/projects", new CreateProjectRequest
        {
            Title = "Victim Project",
            Description = "This project belongs only to the authenticated owner.",
            ImageUrl = "https://example.com/images/victim-project.png",
            PortfolioUserId = owner.PortfolioUserId!.Value
        });
        HttpResponseMessage createdSkill = await client.PostAsJsonAsync("/api/skills", new CreateSkillRequest
        {
            Name = "Victim Skill",
            Level = "Beginner",
            PortfolioUserId = owner.PortfolioUserId.Value
        });
        ProjectResponse? project = await createdProject.Content.ReadFromJsonAsync<ProjectResponse>(AuthTestClient.JsonOptions);
        SkillResponse? skill = await createdSkill.Content.ReadFromJsonAsync<SkillResponse>(AuthTestClient.JsonOptions);

        AuthTestClient.UseBearer(client, attacker.Token);
        HttpResponseMessage spoofedProjectCreate = await client.PostAsJsonAsync("/api/projects", new CreateProjectRequest
        {
            Title = "Stolen Project",
            Description = "Changing the portfolio id must not transfer ownership.",
            ImageUrl = "https://example.com/images/stolen-project.png",
            PortfolioUserId = owner.PortfolioUserId.Value
        });
        HttpResponseMessage foreignProjectUpdate = await client.PutAsJsonAsync($"/api/projects/{project!.Id}", new UpdateProjectRequest
        {
            Title = "Hijacked Project",
            Description = "Another user must not update this project by changing the resource id.",
            ImageUrl = "https://example.com/images/hijacked-project.png"
        });
        HttpResponseMessage foreignSkillUpdate = await client.PutAsJsonAsync($"/api/skills/{skill!.Id}", new UpdateSkillRequest
        {
            Name = "Hijacked Skill",
            Level = "Expert"
        });
        HttpResponseMessage foreignProjectDelete = await client.DeleteAsync($"/api/projects/{project.Id}");
        HttpResponseMessage foreignSkillDelete = await client.DeleteAsync($"/api/skills/{skill.Id}");
        HttpResponseMessage foreignProfileUpdate = await client.PutAsJsonAsync($"/api/profiles/{owner.PortfolioUserId}", new UpdateProfileRequest
        {
            Name = "Hijacked Victim",
            Bio = "Changing the profile id must not prove ownership of another portfolio.",
            ProfileImageUrl = "https://example.com/images/hijacked-victim.png"
        });
        HttpResponseMessage seededProjectUpdate = await client.PutAsJsonAsync("/api/projects/1", new UpdateProjectRequest
        {
            Title = "Seed Hijack",
            Description = "An ordinary user must not edit a seeded portfolio project.",
            ImageUrl = "https://example.com/images/seed-hijack.png"
        });

        Assert.That(spoofedProjectCreate.StatusCode, Is.EqualTo(HttpStatusCode.Forbidden));
        Assert.That(foreignProjectUpdate.StatusCode, Is.EqualTo(HttpStatusCode.Forbidden));
        Assert.That(foreignSkillUpdate.StatusCode, Is.EqualTo(HttpStatusCode.Forbidden));
        Assert.That(foreignProjectDelete.StatusCode, Is.EqualTo(HttpStatusCode.Forbidden));
        Assert.That(foreignSkillDelete.StatusCode, Is.EqualTo(HttpStatusCode.Forbidden));
        Assert.That(foreignProfileUpdate.StatusCode, Is.EqualTo(HttpStatusCode.Forbidden));
        Assert.That(seededProjectUpdate.StatusCode, Is.EqualTo(HttpStatusCode.Forbidden));

        client.DefaultRequestHeaders.Authorization = null;
        HttpResponseMessage stillThere = await client.GetAsync($"/api/projects/{project.Id}");
        ProjectResponse? remaining = await stillThere.Content.ReadFromJsonAsync<ProjectResponse>(AuthTestClient.JsonOptions);
        Assert.That(stillThere.StatusCode, Is.EqualTo(HttpStatusCode.OK));
        Assert.That(remaining!.Title, Is.EqualTo("Victim Project"));
    }
}
