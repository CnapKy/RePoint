using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Logging;
using RePoint.Data;
using RePoint.Data.Entities;

namespace RePoint.Services;

public sealed class AccountService(
    IAccountStore store,
    ILogger<AccountService> logger)
{
    private const string DefaultRole = "User";
    public const string RegistrationUnavailable = nameof(RegistrationUnavailable);

    public async Task<RegistrationResult> RegisterAsync(string email, string password, CancellationToken ct)
    {
        if (!await store.RoleExistsAsync(DefaultRole))
        {
            logger.LogError("Cannot create RePoint accounts because the default Identity role is missing.");
            return new RegistrationResult(null, [new IdentityError { Code = RegistrationUnavailable }]);
        }

        var address = email.Trim();
        var user = new ApplicationUser { UserName = address, Email = address };
        var result = await store.CreateWithRoleAsync(user, password, DefaultRole, ct);
        return new RegistrationResult(result.Succeeded ? user : null, result.Errors);
    }

    public async Task<AccountProfile> GetProfileAsync(ApplicationUser user)
        => new(user.Email, (await store.GetRolesAsync(user)).ToArray());

    public async Task<UpdateDisplayNameResult> UpdateDisplayNameAsync(ApplicationUser user, string? value)
    {
        var displayName = string.IsNullOrWhiteSpace(value) ? null : value.Trim();
        if (displayName?.Any(char.IsControl) == true)
            return UpdateDisplayNameResult.Invalid;

        if (string.Equals(displayName, user.DisplayName, StringComparison.Ordinal))
            return UpdateDisplayNameResult.Unchanged;

        var originalName = user.DisplayName;
        user.DisplayName = displayName;
        var result = await store.UpdateAsync(user);
        if (result.Succeeded)
            return UpdateDisplayNameResult.Saved;

        user.DisplayName = originalName;
        return UpdateDisplayNameResult.Failed;
    }
}

public sealed record AccountProfile(string? Email, IReadOnlyList<string> Roles);

public sealed record RegistrationResult(ApplicationUser? User, IEnumerable<IdentityError> Errors);

public enum UpdateDisplayNameResult
{
    Saved,
    Unchanged,
    Invalid,
    Failed
}
