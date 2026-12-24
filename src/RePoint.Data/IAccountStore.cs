using Microsoft.AspNetCore.Identity;
using RePoint.Data.Entities;

namespace RePoint.Data;

public interface IAccountStore
{
    Task<bool> RoleExistsAsync(string role);
    Task<IdentityResult> CreateWithRoleAsync(ApplicationUser user, string password, string role, CancellationToken ct);
    Task<IList<string>> GetRolesAsync(ApplicationUser user);
    Task<IdentityResult> UpdateAsync(ApplicationUser user);
}
