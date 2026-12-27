namespace SkillSnap.Api.Contracts;

public sealed class SkillResponse
{
    public int Id { get; set; }

    public string Name { get; set; } = string.Empty;

    public string Level { get; set; } = string.Empty;

    public int PortfolioUserId { get; set; }
}
