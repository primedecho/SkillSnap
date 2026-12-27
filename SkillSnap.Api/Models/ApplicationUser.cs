using Microsoft.AspNetCore.Identity;

namespace SkillSnap.Api.Models;

/// <summary>
/// Identity account for a SkillSnap user. Each registered account owns one portfolio profile.
/// </summary>
public class ApplicationUser : IdentityUser
{
    public int? PortfolioUserId { get; set; }

    public PortfolioUser? PortfolioUser { get; set; }
}
