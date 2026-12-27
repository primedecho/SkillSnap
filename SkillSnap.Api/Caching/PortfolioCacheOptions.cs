namespace SkillSnap.Api.Caching;

public sealed class PortfolioCacheOptions
{
    public const string SectionName = "Cache";

    public int PortfolioSeconds { get; set; } = 30;
}
