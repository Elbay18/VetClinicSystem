using Microsoft.AspNetCore.Identity;
using VetClinicSystem.Models;

namespace VetClinicSystem.Services;

public sealed record SeededVetAccount(string Email, string FullName, string LicenseNumber);

public class RoleSyncService
{
    public const string AdminEmail = "B241210565@sakarya.edu.tr";
    public const string DefaultStaffPassword = "sau";

    public static readonly IReadOnlyList<SeededVetAccount> VeterinarianAccounts =
    [
        new("ahmet.yilmaz@vetclinic.local", "Uzm. Vet. Hek. Ahmet Yılmaz", "VET-1001"),
        new("elif.kaya@vetclinic.local", "Op. Dr. Vet. Elif Kaya", "VET-1002"),
        new("can.demir@vetclinic.local", "Uzm. Vet. Hek. Can Demir", "VET-1003"),
        new("zeynep.arslan@vetclinic.local", "Vet. Hek. Zeynep Arslan", "VET-1004")
    ];

    private readonly UserManager<ApplicationUser> _userManager;
    private readonly RoleManager<IdentityRole> _roleManager;

    public RoleSyncService(
        UserManager<ApplicationUser> userManager,
        RoleManager<IdentityRole> roleManager)
    {
        _userManager = userManager;
        _roleManager = roleManager;
    }

    public async Task EnsureRolesAndStaffUsersAsync()
    {
        foreach (var roleName in new[] { "Admin", "Veterinarian", "Üye" })
        {
            if (!await _roleManager.RoleExistsAsync(roleName))
            {
                await _roleManager.CreateAsync(new IdentityRole(roleName));
            }
        }

        await EnsureUserWithRoleAsync(AdminEmail, "Sistem Yöneticisi", "Admin", DefaultStaffPassword);

        foreach (var vet in VeterinarianAccounts)
        {
            await EnsureUserWithRoleAsync(vet.Email, vet.FullName, "Veterinarian", DefaultStaffPassword);
        }
    }

    public async Task EnforceRoleForEmailAsync(ApplicationUser user)
    {
        await EnsureRolesAndStaffUsersAsync();

        var email = (user.Email ?? user.UserName ?? string.Empty).Trim();

        if (string.Equals(email, AdminEmail, StringComparison.OrdinalIgnoreCase))
        {
            await SetSingleRoleAsync(user, "Admin");
            return;
        }

        var matchedVet = VeterinarianAccounts.FirstOrDefault(v =>
            string.Equals(v.Email, email, StringComparison.OrdinalIgnoreCase));

        if (matchedVet is not null)
        {
            if (user.FullName != matchedVet.FullName)
            {
                user.FullName = matchedVet.FullName;
            }
            await SetSingleRoleAsync(user, "Veterinarian");
            return;
        }

        await SetSingleRoleAsync(user, "Üye");
    }

    private async Task EnsureUserWithRoleAsync(string email, string fullName, string roleName, string password)
    {
        var user = await _userManager.FindByEmailAsync(email);
        if (user is null)
        {
            user = new ApplicationUser
            {
                UserName = email,
                Email = email,
                FullName = fullName,
                Role = roleName,
                EmailConfirmed = true
            };
            var createResult = await _userManager.CreateAsync(user, password);
            if (!createResult.Succeeded) return;
        }
        else if (user.FullName != fullName)
        {
            user.FullName = fullName;
        }

        await SetSingleRoleAsync(user, roleName);
    }

    private async Task SetSingleRoleAsync(ApplicationUser user, string targetRole)
    {
        var currentRoles = await _userManager.GetRolesAsync(user);
        var rolesToRemove = currentRoles
            .Where(r => !string.Equals(r, targetRole, StringComparison.OrdinalIgnoreCase))
            .ToArray();

        if (rolesToRemove.Length > 0)
        {
            await _userManager.RemoveFromRolesAsync(user, rolesToRemove);
        }

        if (!await _userManager.IsInRoleAsync(user, targetRole))
        {
            await _userManager.AddToRoleAsync(user, targetRole);
        }

        if (user.Role != targetRole)
        {
            user.Role = targetRole;
            await _userManager.UpdateAsync(user);
        }
    }
}