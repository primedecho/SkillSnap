using System.Security.Claims;
using System.Text;
using System.Text.Json;

namespace SkillSnap.Client.Auth;

public static class JwtTokenReader
{
    public static bool TryRead(string token, out JwtTokenInfo info)
    {
        info = new JwtTokenInfo();
        if (string.IsNullOrWhiteSpace(token))
        {
            return false;
        }

        string[] parts = token.Split('.');
        if (parts.Length != 3)
        {
            return false;
        }

        try
        {
            string json = Encoding.UTF8.GetString(Base64UrlDecode(parts[1]));
            using JsonDocument document = JsonDocument.Parse(json);
            JsonElement root = document.RootElement;

            DateTimeOffset? expiresAt = null;
            if (root.TryGetProperty("exp", out JsonElement exp) && exp.TryGetInt64(out long expSeconds))
            {
                expiresAt = DateTimeOffset.FromUnixTimeSeconds(expSeconds);
            }

            var roles = new List<string>();
            AddClaimValues(root, ClaimTypes.Role, roles);
            AddClaimValues(root, "role", roles);
            AddClaimValues(root, "roles", roles);

            info = new JwtTokenInfo
            {
                UserId = ReadString(root, ClaimTypes.NameIdentifier)
                    ?? ReadString(root, "nameid")
                    ?? ReadString(root, "sub"),
                Email = ReadString(root, ClaimTypes.Email) ?? ReadString(root, "email"),
                Name = ReadString(root, ClaimTypes.Name) ?? ReadString(root, "unique_name") ?? ReadString(root, "sub"),
                PortfolioUserId = ReadInt(root, "portfolio_user_id"),
                Roles = roles.Distinct(StringComparer.Ordinal).ToArray(),
                ExpiresAt = expiresAt
            };
            return true;
        }
        catch (FormatException)
        {
            return false;
        }
        catch (JsonException)
        {
            return false;
        }
    }

    private static void AddClaimValues(JsonElement root, string propertyName, List<string> values)
    {
        if (!root.TryGetProperty(propertyName, out JsonElement element))
        {
            return;
        }

        if (element.ValueKind == JsonValueKind.String)
        {
            string? value = element.GetString();
            if (!string.IsNullOrWhiteSpace(value))
            {
                values.Add(value);
            }
        }
        else if (element.ValueKind == JsonValueKind.Array)
        {
            foreach (JsonElement item in element.EnumerateArray())
            {
                string? value = item.GetString();
                if (!string.IsNullOrWhiteSpace(value))
                {
                    values.Add(value);
                }
            }
        }
    }

    private static string? ReadString(JsonElement root, string propertyName)
    {
        return root.TryGetProperty(propertyName, out JsonElement element) && element.ValueKind == JsonValueKind.String
            ? element.GetString()
            : null;
    }

    private static int? ReadInt(JsonElement root, string propertyName)
    {
        if (!root.TryGetProperty(propertyName, out JsonElement element))
        {
            return null;
        }

        if (element.ValueKind == JsonValueKind.Number && element.TryGetInt32(out int number))
        {
            return number;
        }

        return element.ValueKind == JsonValueKind.String && int.TryParse(element.GetString(), out int parsed)
            ? parsed
            : null;
    }

    private static byte[] Base64UrlDecode(string input)
    {
        string padded = input.Replace('-', '+').Replace('_', '/');
        padded = padded.PadRight(padded.Length + (4 - padded.Length % 4) % 4, '=');
        return Convert.FromBase64String(padded);
    }
}

public sealed class JwtTokenInfo
{
    public string? UserId { get; init; }

    public string? Email { get; init; }

    public string? Name { get; init; }

    public int? PortfolioUserId { get; init; }

    public IReadOnlyList<string> Roles { get; init; } = [];

    public DateTimeOffset? ExpiresAt { get; init; }

    public bool IsExpired => ExpiresAt is DateTimeOffset expiresAt && expiresAt <= DateTimeOffset.UtcNow;
}
