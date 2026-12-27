using System.ComponentModel.DataAnnotations;
using SkillSnap.Api.Validation;

namespace SkillSnap.Api.Contracts;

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
    public string ProfileImageUrl { get; set; } = string.Empty;
}
