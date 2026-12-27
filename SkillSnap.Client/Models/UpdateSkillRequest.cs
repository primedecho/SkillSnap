using System.ComponentModel.DataAnnotations;
using SkillSnap.Client.Validation;

namespace SkillSnap.Client.Models;

public sealed class UpdateSkillRequest
{
    [Required]
    [StringLength(80, MinimumLength = 1)]
    public string Name { get; set; } = string.Empty;

    [Required]
    [SkillLevel]
    public string Level { get; set; } = string.Empty;
}
