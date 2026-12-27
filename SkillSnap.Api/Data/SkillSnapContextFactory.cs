using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace SkillSnap.Api.Data;

public class SkillSnapContextFactory : IDesignTimeDbContextFactory<SkillSnapContext>
{
    public SkillSnapContext CreateDbContext(string[] args)
    {
        Directory.CreateDirectory("App_Data");

        var options = new DbContextOptionsBuilder<SkillSnapContext>()
            .UseSqlite("Data Source=App_Data/skillsnap.db")
            .Options;

        return new SkillSnapContext(options);
    }
}
