namespace SkillSnap.Client.Models;

/// <summary>
/// Display model for a portfolio profile returned by the API.
/// </summary>
public sealed class PortfolioProfile
{
    public int Id { get; set; }

    public string Name { get; set; } = string.Empty;

    public string Bio { get; set; } = string.Empty;

    public string ProfileImageUrl { get; set; } = string.Empty;

    public List<PortfolioProject> Projects { get; set; } = [];

    public List<PortfolioSkill> Skills { get; set; } = [];
}
