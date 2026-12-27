using Microsoft.EntityFrameworkCore;
using SkillSnap.Api.Models;

namespace SkillSnap.Api.Data;

/// <summary>
/// Inserts fictional sample portfolios when matching records are missing.
/// Safe to run more than once.
/// </summary>
public static class DatabaseSeeder
{
    public static SeedResult Seed(SkillSnapContext context)
    {
        ArgumentNullException.ThrowIfNull(context);

        int usersAdded = 0;
        int projectsAdded = 0;
        int skillsAdded = 0;

        foreach (PortfolioUser sample in CreateSampleUsers())
        {
            PortfolioUser? existing = context.PortfolioUsers
                .Include(user => user.Projects)
                .Include(user => user.Skills)
                .FirstOrDefault(user => user.Name == sample.Name);

            if (existing is null)
            {
                context.PortfolioUsers.Add(sample);
                usersAdded++;
                projectsAdded += sample.Projects.Count;
                skillsAdded += sample.Skills.Count;
                continue;
            }

            existing.ProfileImageUrl = sample.ProfileImageUrl;

            foreach (Project sampleProject in sample.Projects)
            {
                Project? existingProject = existing.Projects.FirstOrDefault(project => project.Title == sampleProject.Title);
                if (existingProject is null)
                {
                    existing.Projects.Add(sampleProject);
                    projectsAdded++;
                }
                else
                {
                    existingProject.ImageUrl = sampleProject.ImageUrl;
                }
            }

            foreach (Skill sampleSkill in sample.Skills)
            {
                if (existing.Skills.All(skill => skill.Name != sampleSkill.Name))
                {
                    existing.Skills.Add(sampleSkill);
                    skillsAdded++;
                }
            }
        }

        context.SaveChanges();

        return new SeedResult(
            usersAdded,
            projectsAdded,
            skillsAdded,
            context.PortfolioUsers.Count(),
            context.Projects.Count(),
            context.Skills.Count());
    }

    private static IEnumerable<PortfolioUser> CreateSampleUsers()
    {
        yield return new PortfolioUser
        {
            Name = "Maya Chen",
            Bio = "Full-stack engineer who builds accessible Blazor interfaces and ASP.NET Core APIs.",
            ProfileImageUrl = "https://localhost:7211/images/maya-chen.svg",
            Projects =
            {
                new Project
                {
                    Title = "Harbor Board",
                    Description = "A kanban board for small product teams with keyboard-first workflows.",
                    ImageUrl = "https://localhost:7211/images/harbor-board.svg"
                },
                new Project
                {
                    Title = "Lumen Notes",
                    Description = "A markdown notebook that syncs drafts between desktop and mobile browsers.",
                    ImageUrl = "https://localhost:7211/images/lumen-notes.svg"
                }
            },
            Skills =
            {
                new Skill { Name = "C#", Level = Skill.Advanced },
                new Skill { Name = "Blazor", Level = Skill.Intermediate },
                new Skill { Name = "SQLite", Level = Skill.Intermediate }
            }
        };

        yield return new PortfolioUser
        {
            Name = "Luis Ortega",
            Bio = "Product designer focused on clear information architecture and inclusive visual systems.",
            ProfileImageUrl = "https://localhost:7211/images/luis-ortega.svg",
            Projects =
            {
                new Project
                {
                    Title = "Atlas Maps",
                    Description = "An interactive campus map with high-contrast routes and screen-reader labels.",
                    ImageUrl = "https://localhost:7211/images/atlas-maps.svg"
                }
            },
            Skills =
            {
                new Skill { Name = "Figma", Level = Skill.Expert },
                new Skill { Name = "Accessibility", Level = Skill.Advanced },
                new Skill { Name = "CSS", Level = Skill.Advanced }
            }
        };

        yield return new PortfolioUser
        {
            Name = "Aisha Rahman",
            Bio = "Cloud architect who designs reliable APIs, observability, and cost-aware infrastructure.",
            ProfileImageUrl = "https://localhost:7211/images/aisha-rahman.svg",
            Projects =
            {
                new Project
                {
                    Title = "Pulse Relay",
                    Description = "A health dashboard that aggregates API latency, error rates, and deploy history.",
                    ImageUrl = "https://localhost:7211/images/pulse-relay.svg"
                },
                new Project
                {
                    Title = "Courier Queue",
                    Description = "A background job viewer for retrying failed notifications with audit history.",
                    ImageUrl = "https://localhost:7211/images/courier-queue.svg"
                }
            },
            Skills =
            {
                new Skill { Name = "Azure", Level = Skill.Advanced },
                new Skill { Name = "REST APIs", Level = Skill.Expert },
                new Skill { Name = "C#", Level = Skill.Intermediate }
            }
        };
    }
}

public sealed record SeedResult(
    int UsersAdded,
    int ProjectsAdded,
    int SkillsAdded,
    int TotalUsers,
    int TotalProjects,
    int TotalSkills);
