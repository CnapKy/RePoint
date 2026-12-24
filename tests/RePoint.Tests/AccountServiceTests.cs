using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Logging.Abstractions;
using RePoint.Data;
using RePoint.Data.Entities;
using RePoint.Services;
using Xunit;

namespace RePoint.Tests;

public sealed class AccountServiceTests
{
    private readonly StoreStub store = new();
    private readonly AccountService accounts;

    public AccountServiceTests() => accounts = new AccountService(store, NullLogger<AccountService>.Instance);

    [Fact]
    public async Task RegistrationTrimsTheAddressAndAssignsOnlyTheDefaultRole()
    {
        var result = await accounts.RegisterAsync("  demo@example.test  ", Guid.NewGuid().ToString(), CancellationToken.None);

        Assert.NotNull(result.User);
        Assert.Same(store.CreatedUser, result.User);
        Assert.Equal("demo@example.test", result.User.Email);
        Assert.Equal(result.User.Email, result.User.UserName);
        Assert.Equal("User", store.CreatedRole);
        Assert.Empty(result.Errors);
    }

    [Fact]
    public async Task MissingDefaultRoleStopsRegistrationBeforeWriting()
    {
        store.RoleAvailable = false;

        var result = await accounts.RegisterAsync("demo@example.test", Guid.NewGuid().ToString(), CancellationToken.None);

        Assert.Null(store.CreatedUser);
        Assert.Null(result.User);
        Assert.Equal(AccountService.RegistrationUnavailable, Assert.Single(result.Errors).Code);
    }

    [Fact]
    public async Task FailedRegistrationReturnsIdentityErrorsWithoutSigningInAUser()
    {
        var error = new IdentityError { Code = nameof(IdentityErrorDescriber.DuplicateUserName) };
        store.Result = IdentityResult.Failed(error);

        var result = await accounts.RegisterAsync("demo@example.test", Guid.NewGuid().ToString(), CancellationToken.None);

        Assert.Null(result.User);
        Assert.Same(error, Assert.Single(result.Errors));
    }

    [Fact]
    public async Task ProfileContainsOnlyTheAssignedRoles()
    {
        var user = new ApplicationUser { Email = "demo@example.test" };
        var profile = await accounts.GetProfileAsync(user);

        Assert.Equal(user.Email, profile.Email);
        Assert.Equal("User", Assert.Single(profile.Roles));
    }

    [Theory]
    [InlineData("  Ново име  ", "Ново име")]
    [InlineData("    ", null)]
    [InlineData(null, null)]
    public async Task DisplayNameIsTrimmedOrClearedBeforeSaving(string? input, string? expected)
    {
        var user = new ApplicationUser { DisplayName = "Преди" };

        var result = await accounts.UpdateDisplayNameAsync(user, input);

        Assert.Equal(UpdateDisplayNameResult.Saved, result);
        Assert.Equal(1, store.Updates);
        Assert.Equal(expected, store.AttemptedName);
        Assert.Equal(expected, user.DisplayName);
    }

    [Theory]
    [InlineData(" Демо ", UpdateDisplayNameResult.Unchanged)]
    [InlineData("Име\nна два реда", UpdateDisplayNameResult.Invalid)]
    [InlineData("Име\tс табулация", UpdateDisplayNameResult.Invalid)]
    public async Task UnchangedOrInvalidNamesDoNotReachStorage(string input, UpdateDisplayNameResult expected)
    {
        var user = new ApplicationUser { DisplayName = "Демо" };
        Assert.Equal(expected, await accounts.UpdateDisplayNameAsync(user, input));
        Assert.Equal("Демо", user.DisplayName);
        Assert.Equal(0, store.Updates);
    }

    [Fact]
    public async Task FailedUpdateRestoresThePreviousName()
    {
        store.Result = IdentityResult.Failed(new IdentityError());
        var user = new ApplicationUser { DisplayName = "Преди" };

        var result = await accounts.UpdateDisplayNameAsync(user, "След");

        Assert.Equal(UpdateDisplayNameResult.Failed, result);
        Assert.Equal("След", store.AttemptedName);
        Assert.Equal("Преди", user.DisplayName);
    }

    private sealed class StoreStub : IAccountStore
    {
        public bool RoleAvailable { get; set; } = true;
        public IdentityResult Result { get; set; } = IdentityResult.Success;
        public ApplicationUser? CreatedUser { get; private set; }
        public string? CreatedRole { get; private set; }
        public int Updates { get; private set; }
        public string? AttemptedName { get; private set; }

        public Task<bool> RoleExistsAsync(string role) => Task.FromResult(RoleAvailable && role == "User");

        public Task<IdentityResult> CreateWithRoleAsync(
            ApplicationUser user, string password, string role, CancellationToken ct)
        {
            CreatedUser = user;
            CreatedRole = role;
            return Task.FromResult(Result);
        }

        public Task<IList<string>> GetRolesAsync(ApplicationUser user) => Task.FromResult<IList<string>>(["User"]);

        public Task<IdentityResult> UpdateAsync(ApplicationUser user)
        {
            Updates++;
            AttemptedName = user.DisplayName;
            return Task.FromResult(Result);
        }
    }
}
