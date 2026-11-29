
using CampusOne.Infrastructure.Identity;
using Microsoft.AspNetCore.Identity;

namespace CampusOne.Infrastructure.Persistence.Seeders;

public static class IdentitySeeder
{
    public static async Task SeedAsync(
        RoleManager<IdentityRole> roleManager,
        UserManager<ApplicationUser> userManager)
    {
        // Create Admin role
        const string adminRole = "Admin";

        if (!await roleManager.RoleExistsAsync(adminRole))
        {
            var result = await roleManager.CreateAsync(
                new IdentityRole(adminRole));

            if (!result.Succeeded)
            {
                throw new Exception(
                    string.Join(", ", result.Errors.Select(e => e.Description)));
            }
        }

        // Create Student role
        const string studentRole = "Student";

        if (!await roleManager.RoleExistsAsync(studentRole))
        {
            var result = await roleManager.CreateAsync(
                new IdentityRole(studentRole));

            if (!result.Succeeded)
            {
                throw new Exception(
                    string.Join(", ", result.Errors.Select(e => e.Description)));
            }
        }

        // Find existing Admin account
        const string adminEmail = "noran1@gmail.com";

        var adminUser = await userManager.FindByEmailAsync(adminEmail);

        if (adminUser == null)
        {
            throw new Exception(
                $"Admin account {adminEmail} was not found.");
        }

        // Assign Admin role
        if (!await userManager.IsInRoleAsync(adminUser, adminRole))
        {
            var result = await userManager.AddToRoleAsync(
                adminUser, adminRole);

            if (!result.Succeeded)
            {
                throw new Exception(
                    string.Join(", ", result.Errors.Select(e => e.Description)));
            }
        }
    }
}
