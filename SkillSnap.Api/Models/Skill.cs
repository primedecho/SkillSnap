using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Text.Json.Serialization;

namespace SkillSnap.Api.Models;

/// <summary>
/// A named skill and proficiency level that belongs to one <see cref="PortfolioUser"/>.
/// </summary>
public class Skill
{
    public const string Beginner = "Beginner";
    public const string Intermediate = "Intermediate";
    public const string Advanced = "Advanced";
    public const string Expert = "Expert";

    [Key]
    public int Id { get; set; }

    [Required]
    [StringLength(80, MinimumLength = 1)]
    public string Name { get; set; } = string.Empty;

    [Required]
    [StringLength(40)]
    [RegularExpression("^(Beginner|Intermediate|Advanced|Expert)$")]
    public string Level { get; set; } = string.Empty;

    [ForeignKey(nameof(PortfolioUser))]
    [Range(1, int.MaxValue)]
    public int PortfolioUserId { get; set; }

    [JsonIgnore]
    public PortfolioUser? PortfolioUser { get; set; }
}
