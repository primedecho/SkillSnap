using System.Text.Json.Serialization;

namespace SkillSnap.Client.Models;

public sealed class UserSession
{
    public string Token { get; set; } = string.Empty;

    public DateTimeOffset ExpiresAt { get; set; }

    public string Email { get; set; } = string.Empty;

    public string UserId { get; set; } = string.Empty;

    public IReadOnlyList<string> Roles { get; set; } = [];

    public int? PortfolioUserId { get; set; }

    [JsonIgnore]
    public bool IsExpired => ExpiresAt <= DateTimeOffset.UtcNow;
}
