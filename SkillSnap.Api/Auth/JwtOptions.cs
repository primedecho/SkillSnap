namespace SkillSnap.Api.Auth;

public sealed class JwtOptions
{
    public const string SectionName = "Jwt";

    public string Issuer { get; set; } = "SkillSnap";

    public string Audience { get; set; } = "SkillSnap.Client";

    public string Key { get; set; } = string.Empty;

    public int ExpiresMinutes { get; set; } = 60;
}
