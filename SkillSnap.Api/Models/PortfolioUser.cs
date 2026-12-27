using System.ComponentModel.DataAnnotations;

namespace SkillSnap.Api.Models;

/// <summary>
/// A portfolio owner who can publish projects and skills.
/// </summary>
public class PortfolioUser
{
    [Key]
    public int Id { get; set; }

    [Required]
    [StringLength(100, MinimumLength = 2)]
    public string Name { get; set; } = string.Empty;

    [Required]
    [StringLength(1000, MinimumLength = 10)]
    public string Bio { get; set; } = string.Empty;

    [Required]
    [StringLength(500)]
    [Url]
    public string ProfileImageUrl { get; set; } = string.Empty;

    public string? ApplicationUserId { get; set; }

    public ApplicationUser? ApplicationUser { get; set; }

    public ICollection<Project> Projects { get; set; } = new List<Project>();

    public ICollection<Skill> Skills { get; set; } = new List<Skill>();
}
