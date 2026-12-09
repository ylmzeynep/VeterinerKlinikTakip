using Microsoft.AspNetCore.Identity;

namespace VeterinerKlinikTakip.Data;

public static class IdentitySeeder
{
    public static async Task SeedRolesAsync(
        RoleManager<IdentityRole> roleManager)
    {
        string[] roles = { "Admin", "Veterinarian", "Member" };

        foreach (var roleName in roles)
        {
            if (!await roleManager.RoleExistsAsync(roleName))
            {
                var result = await roleManager.CreateAsync(
                    new IdentityRole(roleName));

                if (!result.Succeeded)
                {
                    throw new InvalidOperationException(
                        $"Rol oluşturulamadı: {roleName}");
                }
            }
        }
    }
}