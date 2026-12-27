using System.ComponentModel.DataAnnotations;

namespace SkillSnap.Client.Validation;

[AttributeUsage(AttributeTargets.Property | AttributeTargets.Field)]
public sealed class SkillLevelAttribute : ValidationAttribute
{
    private static readonly string[] AllowedLevels =
    [
        "Beginner",
        "Intermediate",
        "Advanced",
        "Expert"
    ];

    public SkillLevelAttribute()
        : base("The {0} field must be Beginner, Intermediate, Advanced, or Expert.")
    {
    }

    public override bool IsValid(object? value)
    {
        return value is string text
            && AllowedLevels.Any(level => string.Equals(level, text.Trim(), StringComparison.OrdinalIgnoreCase));
    }
}
