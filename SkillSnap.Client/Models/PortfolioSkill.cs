namespace SkillSnap.Client.Models;

/// <summary>
/// Display model for a skill returned by the API.
/// </summary>
public sealed class PortfolioSkill
{
    public int Id { get; set; }

    public string Name { get; set; } = string.Empty;

    public string Level { get; set; } = string.Empty;

    public int PortfolioUserId { get; set; }
}
