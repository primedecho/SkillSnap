using System.ComponentModel.DataAnnotations;

namespace SkillSnap.Api.Validation;

/// <summary>
/// Requires an absolute HTTP or HTTPS URL and rejects unsafe schemes.
/// </summary>
[AttributeUsage(AttributeTargets.Property | AttributeTargets.Field)]
public sealed class SafeHttpUrlAttribute : ValidationAttribute
{
    public SafeHttpUrlAttribute()
        : base("The {0} field must be an absolute http or https URL.")
    {
    }

    public override bool IsValid(object? value)
    {
        if (value is null)
        {
            return true;
        }

        if (value is not string text || string.IsNullOrWhiteSpace(text))
        {
            return false;
        }

        if (!Uri.TryCreate(text.Trim(), UriKind.Absolute, out Uri? uri))
        {
            return false;
        }

        return uri.Scheme == Uri.UriSchemeHttp || uri.Scheme == Uri.UriSchemeHttps;
    }
}
