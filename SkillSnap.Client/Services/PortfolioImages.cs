namespace SkillSnap.Client.Services;

/// <summary>
/// Resolves portfolio image URLs to local client assets when a remote placeholder is missing or unsafe to load.
/// </summary>
public static class PortfolioImages
{
    public const string ProfileFallback = "images/avatar-placeholder.svg";
    public const string ProjectFallback = "images/project-placeholder.svg";

    private static readonly Dictionary<string, string> LocalDemoImages = new(StringComparer.OrdinalIgnoreCase)
    {
        ["maya-chen.svg"] = "images/maya-chen.svg",
        ["maya-chen.png"] = "images/maya-chen.svg",
        ["luis-ortega.svg"] = "images/luis-ortega.svg",
        ["luis-ortega.png"] = "images/luis-ortega.svg",
        ["aisha-rahman.svg"] = "images/aisha-rahman.svg",
        ["aisha-rahman.png"] = "images/aisha-rahman.svg",
        ["harbor-board.svg"] = "images/harbor-board.svg",
        ["harbor-board.png"] = "images/harbor-board.svg",
        ["lumen-notes.svg"] = "images/lumen-notes.svg",
        ["lumen-notes.png"] = "images/lumen-notes.svg",
        ["northwind-atlas.svg"] = "images/northwind-atlas.svg",
        ["atlas-maps.svg"] = "images/atlas-maps.svg",
        ["atlas-maps.png"] = "images/atlas-maps.svg",
        ["pulse-relay.svg"] = "images/pulse-relay.svg",
        ["pulse-relay.png"] = "images/pulse-relay.svg",
        ["courier-queue.svg"] = "images/courier-queue.svg",
        ["courier-queue.png"] = "images/courier-queue.svg",
        ["tide-watch.svg"] = "images/tide-watch.svg",
        ["tide-watch.png"] = "images/tide-watch.svg",
        ["avatar-placeholder.svg"] = ProfileFallback,
        ["project-placeholder.svg"] = ProjectFallback
    };

    public static string Resolve(string? url, string fallback)
    {
        if (string.IsNullOrWhiteSpace(url))
        {
            return fallback;
        }

        string trimmed = url.Trim();
        if (TryMapLocalDemoImage(trimmed, out string localImage))
        {
            return localImage;
        }

        if (!Uri.TryCreate(trimmed, UriKind.Absolute, out Uri? uri))
        {
            return trimmed.StartsWith("images/", StringComparison.OrdinalIgnoreCase)
                || trimmed.StartsWith("/images/", StringComparison.OrdinalIgnoreCase)
                ? trimmed.TrimStart('/')
                : fallback;
        }

        if (uri.IsLoopback && (uri.AbsolutePath.StartsWith("/images/", StringComparison.OrdinalIgnoreCase)
            || uri.AbsolutePath.Equals("/icon-192.png", StringComparison.OrdinalIgnoreCase)))
        {
            return uri.AbsolutePath.Equals("/icon-192.png", StringComparison.OrdinalIgnoreCase)
                ? ProfileFallback
                : uri.AbsolutePath.TrimStart('/');
        }

        if (uri.Host.Equals("example.com", StringComparison.OrdinalIgnoreCase)
            || uri.Host.Equals("www.example.com", StringComparison.OrdinalIgnoreCase))
        {
            return fallback;
        }

        return trimmed;
    }

    private static bool TryMapLocalDemoImage(string url, out string localImage)
    {
        string fileName = url;
        if (Uri.TryCreate(url, UriKind.Absolute, out Uri? uri))
        {
            fileName = Path.GetFileName(uri.AbsolutePath);
        }
        else
        {
            fileName = Path.GetFileName(url);
        }

        return LocalDemoImages.TryGetValue(fileName, out localImage!);
    }
}
