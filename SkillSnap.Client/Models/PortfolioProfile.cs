namespace SkillSnap.Client.Models;

/// <summary>
/// Display model for a portfolio profile shown by the Blazor components.
/// </summary>
public sealed class PortfolioProfile
{
    public string Name { get; set; } = string.Empty;

    public string Bio { get; set; } = string.Empty;

    public string ProfileImageUrl { get; set; } = string.Empty;

    public List<PortfolioProject> Projects { get; set; } = [];

    public List<PortfolioSkill> Skills { get; set; } = [];
}
