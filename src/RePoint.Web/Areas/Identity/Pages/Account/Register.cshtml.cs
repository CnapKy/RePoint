using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using RePoint.Web.Data;
using RePoint.Web.Models;

namespace RePoint.Web.Areas.Identity.Pages.Account;

[AllowAnonymous]
public class RegisterModel(
    ApplicationDbContext db,
    UserManager<ApplicationUser> userManager,
    SignInManager<ApplicationUser> signInManager,
    RoleManager<IdentityRole> roleManager,
    ILogger<RegisterModel> logger) : PageModel
{
    private const string DefaultRole = "User";

    [BindProperty]
    public RegisterInput Input { get; set; } = new();

    [BindProperty(SupportsGet = true)]
    public string? ReturnUrl { get; set; }

    public async Task<IActionResult> OnPostAsync(CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
            return Page();

        if (!await roleManager.RoleExistsAsync(DefaultRole))
        {
            logger.LogError("Cannot create RePoint accounts because the default Identity role is missing.");
            ModelState.AddModelError(string.Empty, "Регистрацията е временно недостъпна. Опитай отново по-късно.");
            return Page();
        }

        var email = Input.Email.Trim();
        var user = new ApplicationUser { UserName = email, Email = email };

        IdentityResult result;
        try
        {
            result = await CreateAccountAsync(user, cancellationToken);
        }
        catch (DbUpdateException ex) when (ex.InnerException is SqlException { Number: 2601 or 2627 })
        {
            ModelState.AddModelError("Input.Email", "Вече има акаунт с този имейл.");
            return Page();
        }

        if (!result.Succeeded)
        {
            foreach (var error in result.Errors)
                ModelState.AddModelError(string.Empty, error.Description);

            return Page();
        }

        await signInManager.SignInAsync(user, isPersistent: false);
        var destination = Url.IsLocalUrl(ReturnUrl) ? ReturnUrl! : Url.Content("~/");
        return LocalRedirect(destination);
    }

    private async Task<IdentityResult> CreateAccountAsync(ApplicationUser user, CancellationToken cancellationToken)
    {
        // Identity saves the account and its role separately; commit them together.
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        var result = await userManager.CreateAsync(user, Input.Password);
        if (!result.Succeeded)
            return result;

        var roleResult = await userManager.AddToRoleAsync(user, DefaultRole);
        if (roleResult.Succeeded)
            await transaction.CommitAsync(cancellationToken);

        return roleResult;
    }

    public class RegisterInput
    {
        [Required(ErrorMessage = "Въведи имейл.")]
        [EmailAddress(ErrorMessage = "Въведи валиден имейл.")]
        [StringLength(256, ErrorMessage = "Имейлът може да съдържа до 256 знака.")]
        public string Email { get; set; } = string.Empty;

        [Required(ErrorMessage = "Въведи парола.")]
        [StringLength(100, MinimumLength = 10, ErrorMessage = "Паролата трябва да съдържа от 10 до 100 знака.")]
        public string Password { get; set; } = string.Empty;

        [Required(ErrorMessage = "Повтори паролата.")]
        [Compare(nameof(Password), ErrorMessage = "Паролите не съвпадат.")]
        public string ConfirmPassword { get; set; } = string.Empty;
    }
}
