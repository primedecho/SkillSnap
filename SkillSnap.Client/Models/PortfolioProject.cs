namespace SkillSnap.Client.Models;

/// <summary>
/// Display model for a project returned by the API.
/// </summary>
public sealed class PortfolioProject
{
    public int Id { get; set; }

    public string Title { get; set; } = string.Empty;

    public string Description { get; set; } = string.Empty;

    public string ImageUrl { get; set; } = string.Empty;

    public int PortfolioUserId { get; set; }
}
