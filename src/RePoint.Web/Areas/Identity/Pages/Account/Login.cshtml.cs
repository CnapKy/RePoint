using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using RePoint.Data.Entities;

namespace RePoint.Web.Areas.Identity.Pages.Account;

[AllowAnonymous]
public class LoginModel(SignInManager<ApplicationUser> signInManager) : PageModel
{
    [BindProperty]
    public LoginInput Input { get; set; } = new();

    [BindProperty(SupportsGet = true)]
    public string? ReturnUrl { get; set; }

    public async Task<IActionResult> OnPostAsync()
    {
        if (!ModelState.IsValid)
            return Page();

        var destination = Url.IsLocalUrl(ReturnUrl) ? ReturnUrl! : Url.Content("~/");
        var result = await signInManager.PasswordSignInAsync(
            Input.Email.Trim(), Input.Password, Input.RememberMe, lockoutOnFailure: true);

        if (result.Succeeded)
            return LocalRedirect(destination);

        if (result.RequiresTwoFactor)
            return RedirectToPage("./LoginWith2fa", new { ReturnUrl = destination, Input.RememberMe });

        ModelState.AddModelError(string.Empty, result.IsLockedOut
            ? "Входът е временно ограничен. Опитай отново след няколко минути."
            : "Имейлът или паролата са невалидни.");
        return Page();
    }

    public class LoginInput
    {
        [Required(ErrorMessage = "Въведи имейл.")]
        [EmailAddress(ErrorMessage = "Въведи валиден имейл.")]
        [StringLength(256, ErrorMessage = "Имейлът може да съдържа до 256 знака.")]
        public string Email { get; set; } = string.Empty;

        [Required(ErrorMessage = "Въведи парола.")]
        [StringLength(100, ErrorMessage = "Паролата може да съдържа до 100 знака.")]
        public string Password { get; set; } = string.Empty;

        public bool RememberMe { get; set; }
    }
}
