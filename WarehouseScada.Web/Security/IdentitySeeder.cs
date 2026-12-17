using Microsoft.AspNetCore.Identity;

namespace WarehouseScada.Web.Security;

public static class IdentitySeeder
{
    public static async Task SeedAsync(IServiceProvider services)
    {
        var roleManager = services.GetRequiredService<RoleManager<IdentityRole>>();
        var userManager = services.GetRequiredService<UserManager<IdentityUser>>();
        var config = services.GetRequiredService<IConfiguration>();

        string[] roles = [AppRoles.Admin, AppRoles.Operator, AppRoles.Technician];
        foreach (string role in roles)
        {
            if (!await roleManager.RoleExistsAsync(role))
            {
                await roleManager.CreateAsync(new IdentityRole(role));
            }
        }

        string email = config["AdminAccount:Email"] ?? "admin@warehouse.local";
        string password = config["AdminAccount:Password"] ?? "Admin12345";

        var admin = await userManager.FindByEmailAsync(email);
        if (admin == null)
        {
            admin = new IdentityUser
            {
                UserName = email,
                Email = email,
                EmailConfirmed = true
            };
            var result = await userManager.CreateAsync(admin, password);
            if (!result.Succeeded)
            {
                throw new InvalidOperationException("Cannot create admin: " + result.Errors.First().Description);
            }
        }

        if (!await userManager.IsInRoleAsync(admin, AppRoles.Admin))
        {
            await userManager.AddToRoleAsync(admin, AppRoles.Admin);
        }

        // Ensure any pre-existing users without roles get Operator
        foreach (var user in userManager.Users.ToList())
        {
            var userRoles = await userManager.GetRolesAsync(user);
            if (userRoles.Count == 0)
            {
                await userManager.AddToRoleAsync(user, AppRoles.Operator);
            }
        }
    }
}
