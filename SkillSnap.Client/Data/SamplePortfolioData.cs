using SkillSnap.Client.Models;

namespace SkillSnap.Client.Data;

/// <summary>
/// Temporary in-memory sample data for the Blazor UI. This stage does not call the API.
/// </summary>
public static class SamplePortfolioData
{
    public static PortfolioProfile FeaturedProfile { get; } = new()
    {
        Name = "Maya Chen",
        Bio = "Full-stack engineer who builds accessible Blazor interfaces and ASP.NET Core APIs.",
        ProfileImageUrl = "images/maya-chen.svg",
        Projects =
        [
            new PortfolioProject
            {
                Title = "Harbor Board",
                Description = "A kanban board for small product teams with keyboard-first workflows.",
                ImageUrl = "images/harbor-board.svg"
            },
            new PortfolioProject
            {
                Title = "Lumen Notes",
                Description = "A markdown notebook that syncs drafts between desktop and mobile browsers.",
                ImageUrl = "images/lumen-notes.svg"
            },
            new PortfolioProject
            {
                Title = "Northwind Atlas",
                Description = "A documentation site that turns API notes into searchable guides.",
                ImageUrl = "images/northwind-atlas.svg"
            }
        ],
        Skills =
        [
            new PortfolioSkill { Name = "C#", Level = "Advanced" },
            new PortfolioSkill { Name = "Blazor", Level = "Intermediate" },
            new PortfolioSkill { Name = "SQLite", Level = "Intermediate" },
            new PortfolioSkill { Name = "Accessibility", Level = "Advanced" }
        ]
    };
}
