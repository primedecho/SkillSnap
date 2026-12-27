namespace SkillSnap.Client.Models;

/// <summary>
/// Display model for a project card.
/// </summary>
public sealed class PortfolioProject
{
    public string Title { get; set; } = string.Empty;

    public string Description { get; set; } = string.Empty;

    public string ImageUrl { get; set; } = string.Empty;
}
