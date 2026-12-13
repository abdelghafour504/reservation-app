using Microsoft.AspNetCore.Identity;
using ReservationApp.Models;

namespace ReservationApp.Data;

public static class SeedData
{
    public static async Task InitialiserAsync(IServiceProvider services)
    {
        var roleManager = services.GetRequiredService<RoleManager<IdentityRole>>();
        var userManager = services.GetRequiredService<UserManager<IdentityUser>>();

        foreach (var role in new[] { Roles.Admin, Roles.Gerant, Roles.Client })
        {
            if (!await roleManager.RoleExistsAsync(role))
                await roleManager.CreateAsync(new IdentityRole(role));
        }

        await CreerUtilisateurAsync(userManager, "admin@reservation.ma", "Admin@12345", Roles.Admin);
        await CreerUtilisateurAsync(userManager, "gerant@reservation.ma", "Gerant@12345", Roles.Gerant);
    }

    private static async Task CreerUtilisateurAsync(
        UserManager<IdentityUser> userManager, string email, string motDePasse, string role)
    {
        if (await userManager.FindByEmailAsync(email) != null) return;

        var user = new IdentityUser { UserName = email, Email = email, EmailConfirmed = true };
        var result = await userManager.CreateAsync(user, motDePasse);
        if (result.Succeeded)
            await userManager.AddToRoleAsync(user, role);
    }
}