namespace SkillSnap.Api.Caching;

public static class PortfolioCacheKeys
{
    public const string ProjectsAll = "projects:all";

    public const string SkillsAll = "skills:all";

    public static string ProjectsForPortfolio(int portfolioUserId) => $"projects:portfolio:{portfolioUserId}";

    public static string ProjectById(int id) => $"projects:id:{id}";

    public static string SkillsForPortfolio(int? portfolioUserId, string? level)
    {
        string portfolioPart = portfolioUserId is int id ? id.ToString() : "all";
        string levelPart = string.IsNullOrWhiteSpace(level) ? "all" : level.Trim().ToLowerInvariant();
        return $"skills:portfolio:{portfolioPart}:level:{levelPart}";
    }

    public static string SkillById(int id) => $"skills:id:{id}";

    public static string Profile(int id) => $"profile:{id}";
}
