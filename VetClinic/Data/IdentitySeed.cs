using Microsoft.AspNetCore.Identity;
using VetClinic.Models;

namespace VetClinic.Data;

/// <summary>
/// Creates the roles and the default admin account on application startup.
/// The admin email/password are read from the "AdminAccount" section of appsettings;
/// if missing, the assignment's default values are used.
/// </summary>
public static class IdentitySeed
{
    private const string DefaultAdminEmail = "G191210033@sakarya.edu.tr";
    private const string DefaultAdminPassword = "sau";

    public static async Task RunAsync(IServiceProvider services, IConfiguration config)
    {
        var roleManager = services.GetRequiredService<RoleManager<IdentityRole>>();
        var userManager = services.GetRequiredService<UserManager<ApplicationUser>>();

        foreach (var role in Roles.All)
        {
            if (!await roleManager.RoleExistsAsync(role))
                await roleManager.CreateAsync(new IdentityRole(role));
        }

        var email = config["AdminAccount:Email"] ?? DefaultAdminEmail;
        var password = config["AdminAccount:Password"] ?? DefaultAdminPassword;

        var admin = await userManager.FindByEmailAsync(email);
        if (admin == null)
        {
            admin = new ApplicationUser
            {
                UserName = email,
                Email = email,
                EmailConfirmed = true,
                FirstName = "System",
                LastName = "Administrator"
            };
            var result = await userManager.CreateAsync(admin, password);
            if (!result.Succeeded)
                throw new InvalidOperationException("Could not create the admin account: " +
                    string.Join(", ", result.Errors.Select(e => e.Description)));
        }

        if (!await userManager.IsInRoleAsync(admin, Roles.Admin))
            await userManager.AddToRoleAsync(admin, Roles.Admin);
    }
}
