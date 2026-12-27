using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Text.Json.Serialization;

namespace SkillSnap.Api.Models;

/// <summary>
/// A portfolio project that belongs to one <see cref="PortfolioUser"/>.
/// </summary>
public class Project
{
    [Key]
    public int Id { get; set; }

    [Required]
    [StringLength(150, MinimumLength = 2)]
    public string Title { get; set; } = string.Empty;

    [Required]
    [StringLength(2000, MinimumLength = 10)]
    public string Description { get; set; } = string.Empty;

    [Required]
    [StringLength(500)]
    [Url]
    public string ImageUrl { get; set; } = string.Empty;

    [ForeignKey(nameof(PortfolioUser))]
    [Range(1, int.MaxValue)]
    public int PortfolioUserId { get; set; }

    [JsonIgnore]
    public PortfolioUser? PortfolioUser { get; set; }
}
