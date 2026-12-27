namespace SkillSnap.Client.Models;

public sealed class AuthResponse
{
    public string Token { get; set; } = string.Empty;

    public DateTimeOffset ExpiresAt { get; set; }

    public string Email { get; set; } = string.Empty;

    public IReadOnlyList<string> Roles { get; set; } = [];

    public int? PortfolioUserId { get; set; }
}
