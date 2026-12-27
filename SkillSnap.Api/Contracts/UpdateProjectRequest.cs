using System.ComponentModel.DataAnnotations;
using SkillSnap.Api.Validation;

namespace SkillSnap.Api.Contracts;

public sealed class UpdateProjectRequest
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
    public string ImageUrl { get; set; } = string.Empty;
}
