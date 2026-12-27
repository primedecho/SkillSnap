using System.ComponentModel.DataAnnotations;
using SkillSnap.Api.Validation;

namespace SkillSnap.Api.Contracts;

public sealed class CreateSkillRequest
{
    [Required]
    [StringLength(80, MinimumLength = 1)]
    public string Name { get; set; } = string.Empty;

    [Required]
    [StringLength(40)]
    [SkillLevel]
    public string Level { get; set; } = string.Empty;

    [Range(1, int.MaxValue)]
    public int PortfolioUserId { get; set; }
}
