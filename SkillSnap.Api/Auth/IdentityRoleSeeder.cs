using Microsoft.AspNetCore.Identity;

namespace SkillSnap.Api.Auth;

public static class IdentityRoleSeeder
{
    public static async Task SeedAsync(RoleManager<IdentityRole> roleManager)
    {
        foreach (string roleName in new[] { AppRoles.User, AppRoles.Admin })
        {
            if (!await roleManager.RoleExistsAsync(roleName))
            {
                IdentityResult result = await roleManager.CreateAsync(new IdentityRole(roleName));
                if (!result.Succeeded)
                {
                    throw new InvalidOperationException(
                        $"Unable to create the {roleName} role: {string.Join(" ", result.Errors.Select(error => error.Description))}");
                }
            }
        }
    }
}
