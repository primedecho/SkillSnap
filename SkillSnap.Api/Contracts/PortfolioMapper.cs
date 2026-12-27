using SkillSnap.Api.Models;

namespace SkillSnap.Api.Contracts;

public static class PortfolioMapper
{
    public static ProjectResponse ToResponse(Project project) => new()
    {
        Id = project.Id,
        Title = project.Title,
        Description = project.Description,
        ImageUrl = project.ImageUrl,
        PortfolioUserId = project.PortfolioUserId
    };

    public static SkillResponse ToResponse(Skill skill) => new()
    {
        Id = skill.Id,
        Name = skill.Name,
        Level = skill.Level,
        PortfolioUserId = skill.PortfolioUserId
    };

    public static ProfileResponse ToResponse(PortfolioUser user) => new()
    {
        Id = user.Id,
        Name = user.Name,
        Bio = user.Bio,
        ProfileImageUrl = user.ProfileImageUrl,
        Projects = user.Projects
            .OrderBy(project => project.Title)
            .Select(ToResponse)
            .ToList(),
        Skills = user.Skills
            .OrderBy(skill => skill.Name)
            .Select(ToResponse)
            .ToList()
    };
}
