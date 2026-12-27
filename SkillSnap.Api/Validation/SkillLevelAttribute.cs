using System.ComponentModel.DataAnnotations;
using SkillSnap.Api.Models;

namespace SkillSnap.Api.Validation;

/// <summary>
/// Accepts a known skill proficiency level, ignoring case.
/// </summary>
[AttributeUsage(AttributeTargets.Property | AttributeTargets.Field)]
public sealed class SkillLevelAttribute : ValidationAttribute
{
    public SkillLevelAttribute()
        : base("The {0} field must be Beginner, Intermediate, Advanced, or Expert.")
    {
    }

    public override bool IsValid(object? value)
    {
        return value is string text && SkillLevels.TryNormalize(text, out _);
    }
}

public static class SkillLevels
{
    public static readonly string[] All =
    [
        Skill.Beginner,
        Skill.Intermediate,
        Skill.Advanced,
        Skill.Expert
    ];

    public static bool TryNormalize(string? value, out string normalized)
    {
        normalized = string.Empty;
        if (string.IsNullOrWhiteSpace(value))
        {
            return false;
        }

        foreach (string level in All)
        {
            if (string.Equals(level, value.Trim(), StringComparison.OrdinalIgnoreCase))
            {
                normalized = level;
                return true;
            }
        }

        return false;
    }
}
