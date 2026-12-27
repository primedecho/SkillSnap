using System.ComponentModel.DataAnnotations;

namespace SkillSnap.Client.Validation;

[AttributeUsage(AttributeTargets.Property | AttributeTargets.Field)]
public sealed class PasswordComplexityAttribute : ValidationAttribute
{
    public PasswordComplexityAttribute()
        : base("The password must include uppercase, lowercase, a digit, and a non-alphanumeric character.")
    {
    }

    public override bool IsValid(object? value)
    {
        if (value is not string password || string.IsNullOrWhiteSpace(password))
        {
            return true;
        }

        return password.Any(char.IsUpper)
            && password.Any(char.IsLower)
            && password.Any(char.IsDigit)
            && password.Any(ch => !char.IsLetterOrDigit(ch));
    }
}
