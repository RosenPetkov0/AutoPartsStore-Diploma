using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Configuration;

namespace AutoPartsStore.Data;

public static class SeedData
{
    public static async Task Initialize(IServiceProvider serviceProvider, IConfiguration configuration)
    {
        var roleManager = serviceProvider.GetRequiredService<RoleManager<IdentityRole>>();
        var userManager = serviceProvider.GetRequiredService<UserManager<IdentityUser>>();

        // Създаване на роли, ако не съществуват
        string[] roles = ["Admin", "Client"];
        foreach (var role in roles)
        {
            if (!await roleManager.RoleExistsAsync(role))
                await roleManager.CreateAsync(new IdentityRole(role));
        }

        // Създаване на администраторски акаунт, ако не съществува
        var adminEmail = configuration["SeedAdmin:Email"] ?? "admin@auto.bg";
        var adminPassword = configuration["SeedAdmin:Password"]
            ?? throw new InvalidOperationException(
                "SeedAdmin:Password is not configured. Use 'dotnet user-secrets set \"SeedAdmin:Password\" \"YourPassword\"' to set it.");

        if (await userManager.FindByEmailAsync(adminEmail) == null)
        {
            var admin = new IdentityUser
            {
                UserName = adminEmail,
                Email = adminEmail,
                EmailConfirmed = true
            };

            var result = await userManager.CreateAsync(admin, adminPassword);
            if (result.Succeeded)
                await userManager.AddToRoleAsync(admin, "Admin");
        }
    }
}
