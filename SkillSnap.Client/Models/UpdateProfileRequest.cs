using System.ComponentModel.DataAnnotations;
using SkillSnap.Client.Validation;

namespace SkillSnap.Client.Models;

public sealed class UpdateProfileRequest
{
    [Required]
    [StringLength(100, MinimumLength = 2)]
    public string Name { get; set; } = string.Empty;

    [Required]
    [StringLength(1000, MinimumLength = 10)]
    public string Bio { get; set; } = string.Empty;

    [Required]
    [StringLength(500)]
    [SafeHttpUrl]
    [Display(Name = "Profile image URL")]
    public string ProfileImageUrl { get; set; } = string.Empty;
}
