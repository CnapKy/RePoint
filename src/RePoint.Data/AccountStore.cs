using Microsoft.AspNetCore.Identity;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using RePoint.Data.Entities;

namespace RePoint.Data;

internal sealed class AccountStore(
    ApplicationDbContext db,
    UserManager<ApplicationUser> users,
    RoleManager<IdentityRole> roles) : IAccountStore
{
    public Task<bool> RoleExistsAsync(string role) => roles.RoleExistsAsync(role);

    public Task<IdentityResult> UpdateAsync(ApplicationUser user) => users.UpdateAsync(user);

    public Task<IList<string>> GetRolesAsync(ApplicationUser user) => users.GetRolesAsync(user);

    public async Task<IdentityResult> CreateWithRoleAsync(
        ApplicationUser user, string password, string role, CancellationToken ct)
    {
        try
        {
            // Identity saves the account and its role separately; commit them together.
            await using var transaction = await db.Database.BeginTransactionAsync(ct);
            var result = await users.CreateAsync(user, password);
            if (!result.Succeeded)
                return result;

            var roleResult = await users.AddToRoleAsync(user, role);
            if (roleResult.Succeeded)
                await transaction.CommitAsync(ct);

            return roleResult;
        }
        catch (DbUpdateException ex) when (ex.InnerException is SqlException { Number: 2601 or 2627 })
        {
            return IdentityResult.Failed(new IdentityError { Code = nameof(IdentityErrorDescriber.DuplicateUserName) });
        }
    }
}
