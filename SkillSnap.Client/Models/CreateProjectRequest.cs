using System.ComponentModel.DataAnnotations;
using SkillSnap.Client.Validation;

namespace SkillSnap.Client.Models;

public sealed class CreateProjectRequest
{
    [Required]
    [StringLength(150, MinimumLength = 2)]
    public string Title { get; set; } = string.Empty;

    [Required]
    [StringLength(2000, MinimumLength = 10)]
    public string Description { get; set; } = string.Empty;

    [Required]
    [StringLength(500)]
    [SafeHttpUrl]
    [Display(Name = "Image URL")]
    public string ImageUrl { get; set; } = string.Empty;

    [Range(1, int.MaxValue)]
    public int PortfolioUserId { get; set; }
}
