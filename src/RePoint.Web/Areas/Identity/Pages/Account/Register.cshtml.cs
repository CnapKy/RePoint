using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using RePoint.Services;
using RePoint.Data.Entities;

namespace RePoint.Web.Areas.Identity.Pages.Account;

[AllowAnonymous]
public class RegisterModel(AccountService accounts, SignInManager<ApplicationUser> signInManager) : PageModel
{
    [BindProperty]
    public RegisterInput Input { get; set; } = new();

    [BindProperty(SupportsGet = true)]
    public string? ReturnUrl { get; set; }

    public async Task<IActionResult> OnPostAsync(CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
            return Page();

        var result = await accounts.RegisterAsync(Input.Email, Input.Password, cancellationToken);
        if (result.User is null)
        {
            foreach (var error in result.Errors)
            {
                switch (error.Code)
                {
                    case AccountService.RegistrationUnavailable:
                        ModelState.AddModelError(string.Empty, "Регистрацията е временно недостъпна. Опитай отново по-късно.");
                        break;
                    case nameof(IdentityErrorDescriber.DuplicateUserName):
                        ModelState.AddModelError("Input.Email", "Вече има акаунт с този имейл.");
                        break;
                    default:
                        ModelState.AddModelError(string.Empty, error.Description);
                        break;
                }
            }

            return Page();
        }

        await signInManager.SignInAsync(result.User, isPersistent: false);
        var destination = Url.IsLocalUrl(ReturnUrl) ? ReturnUrl! : Url.Content("~/");
        return LocalRedirect(destination);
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
