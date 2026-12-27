using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using SkillSnap.Api.Data;
using SkillSnap.Api.Models;

namespace SkillSnap.Tests;

public class DatabaseFoundationTests
{
    [Test]
    public void InitialCreate_CreatesExpectedTablesAndForeignKeys()
    {
        using IsolatedSqliteDatabase database = IsolatedSqliteDatabase.Create();
        using SkillSnapContext context = database.CreateContext();

        using var connection = new SqliteConnection(database.ConnectionString);
        connection.Open();

        string[] tables = QueryStrings(connection, "SELECT name FROM sqlite_master WHERE type = 'table' ORDER BY name;");
        Assert.That(tables, Does.Contain("PortfolioUsers"));
        Assert.That(tables, Does.Contain("Projects"));
        Assert.That(tables, Does.Contain("Skills"));
        Assert.That(tables, Does.Contain("AspNetUsers"));
        Assert.That(tables, Does.Contain("AspNetRoles"));

        string[] projectForeignKeys = QueryStrings(
            connection,
            "SELECT \"table\" || '.' || \"from\" || '->' || \"to\" FROM pragma_foreign_key_list('Projects');");
        string[] skillForeignKeys = QueryStrings(
            connection,
            "SELECT \"table\" || '.' || \"from\" || '->' || \"to\" FROM pragma_foreign_key_list('Skills');");

        Assert.That(projectForeignKeys, Does.Contain("PortfolioUsers.PortfolioUserId->Id"));
        Assert.That(skillForeignKeys, Does.Contain("PortfolioUsers.PortfolioUserId->Id"));
    }

    [Test]
    public void Seed_PersistsProfilesProjectsAndSkills()
    {
        using IsolatedSqliteDatabase database = IsolatedSqliteDatabase.Create();
        using SkillSnapContext context = database.CreateContext();

        SeedResult result = DatabaseSeeder.Seed(context);

        Assert.That(result.UsersAdded, Is.EqualTo(3));
        Assert.That(result.ProjectsAdded, Is.EqualTo(5));
        Assert.That(result.SkillsAdded, Is.EqualTo(9));
        Assert.That(context.PortfolioUsers.Count(), Is.EqualTo(3));
        Assert.That(context.Projects.Count(), Is.EqualTo(5));
        Assert.That(context.Skills.Count(), Is.EqualTo(9));

        PortfolioUser maya = context.PortfolioUsers
            .Include(user => user.Projects)
            .Include(user => user.Skills)
            .Single(user => user.Name == "Maya Chen");

        Assert.That(maya.Projects, Has.Count.EqualTo(2));
        Assert.That(maya.Skills.Select(skill => skill.Name), Does.Contain("C#"));
        Assert.That(maya.Projects.All(project => project.PortfolioUserId == maya.Id), Is.True);
        Assert.That(maya.Skills.All(skill => skill.PortfolioUserId == maya.Id), Is.True);
    }

    [Test]
    public void Seed_IsIdempotent()
    {
        using IsolatedSqliteDatabase database = IsolatedSqliteDatabase.Create();
        using SkillSnapContext context = database.CreateContext();

        DatabaseSeeder.Seed(context);
        SeedResult second = DatabaseSeeder.Seed(context);

        Assert.That(second.UsersAdded, Is.EqualTo(0));
        Assert.That(second.ProjectsAdded, Is.EqualTo(0));
        Assert.That(second.SkillsAdded, Is.EqualTo(0));
        Assert.That(second.TotalUsers, Is.EqualTo(3));
        Assert.That(second.TotalProjects, Is.EqualTo(5));
        Assert.That(second.TotalSkills, Is.EqualTo(9));
    }

    [Test]
    public void DeletingUser_CascadesToProjectsAndSkills()
    {
        using IsolatedSqliteDatabase database = IsolatedSqliteDatabase.Create();
        using SkillSnapContext context = database.CreateContext();
        DatabaseSeeder.Seed(context);

        PortfolioUser luis = context.PortfolioUsers.Single(user => user.Name == "Luis Ortega");
        context.PortfolioUsers.Remove(luis);
        context.SaveChanges();

        Assert.That(context.Projects.Any(project => project.Title == "Atlas Maps"), Is.False);
        Assert.That(context.Skills.Any(skill => skill.Name == "Figma"), Is.False);
        Assert.That(context.PortfolioUsers.Count(), Is.EqualTo(2));
    }

    private static string[] QueryStrings(SqliteConnection connection, string sql)
    {
        using SqliteCommand command = connection.CreateCommand();
        command.CommandText = sql;
        using SqliteDataReader reader = command.ExecuteReader();

        var values = new List<string>();
        while (reader.Read())
        {
            values.Add(reader.GetString(0));
        }

        return values.ToArray();
    }
}
