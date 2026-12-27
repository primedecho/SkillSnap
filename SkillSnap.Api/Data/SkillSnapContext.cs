using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using SkillSnap.Api.Models;

namespace SkillSnap.Api.Data;

public class SkillSnapContext : IdentityDbContext<ApplicationUser>
{
    public SkillSnapContext(DbContextOptions<SkillSnapContext> options)
        : base(options)
    {
    }

    public DbSet<PortfolioUser> PortfolioUsers => Set<PortfolioUser>();

    public DbSet<Project> Projects => Set<Project>();

    public DbSet<Skill> Skills => Set<Skill>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<PortfolioUser>(entity =>
        {
            entity.ToTable("PortfolioUsers", table =>
            {
                table.HasCheckConstraint("CK_PortfolioUsers_Id", "Id > 0");
            });

            entity.HasKey(user => user.Id);
            entity.Property(user => user.Name).IsRequired().HasMaxLength(100);
            entity.Property(user => user.Bio).IsRequired().HasMaxLength(1000);
            entity.Property(user => user.ProfileImageUrl).IsRequired().HasMaxLength(500);
            entity.Property(user => user.ApplicationUserId).HasMaxLength(450);
            entity.HasIndex(user => user.Name).IsUnique();
            entity.HasIndex(user => user.ApplicationUserId).IsUnique();

            entity.HasMany(user => user.Projects)
                .WithOne(project => project.PortfolioUser)
                .HasForeignKey(project => project.PortfolioUserId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasMany(user => user.Skills)
                .WithOne(skill => skill.PortfolioUser)
                .HasForeignKey(skill => skill.PortfolioUserId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<ApplicationUser>(entity =>
        {
            entity.HasOne(user => user.PortfolioUser)
                .WithOne(profile => profile.ApplicationUser)
                .HasForeignKey<ApplicationUser>(user => user.PortfolioUserId)
                .OnDelete(DeleteBehavior.SetNull);
        });

        modelBuilder.Entity<Project>(entity =>
        {
            entity.ToTable("Projects", table =>
            {
                table.HasCheckConstraint("CK_Projects_Id", "Id > 0");
                table.HasCheckConstraint("CK_Projects_PortfolioUserId", "PortfolioUserId > 0");
            });

            entity.HasKey(project => project.Id);
            entity.Property(project => project.Title).IsRequired().HasMaxLength(150);
            entity.Property(project => project.Description).IsRequired().HasMaxLength(2000);
            entity.Property(project => project.ImageUrl).IsRequired().HasMaxLength(500);
            entity.Property(project => project.PortfolioUserId).IsRequired();
            entity.HasIndex(project => new { project.PortfolioUserId, project.Title }).IsUnique();
        });

        modelBuilder.Entity<Skill>(entity =>
        {
            entity.ToTable("Skills", table =>
            {
                table.HasCheckConstraint("CK_Skills_Id", "Id > 0");
                table.HasCheckConstraint("CK_Skills_PortfolioUserId", "PortfolioUserId > 0");
                table.HasCheckConstraint(
                    "CK_Skills_Level",
                    "Level IN ('Beginner', 'Intermediate', 'Advanced', 'Expert')");
            });

            entity.HasKey(skill => skill.Id);
            entity.Property(skill => skill.Name).IsRequired().HasMaxLength(80);
            entity.Property(skill => skill.Level).IsRequired().HasMaxLength(40);
            entity.Property(skill => skill.PortfolioUserId).IsRequired();
            entity.HasIndex(skill => new { skill.PortfolioUserId, skill.Name }).IsUnique();
            entity.HasIndex(skill => skill.Level);
        });
    }
}
