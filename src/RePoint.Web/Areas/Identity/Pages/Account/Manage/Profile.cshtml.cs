using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using RePoint.Data.Entities;
using RePoint.Services;

namespace RePoint.Web.Areas.Identity.Pages.Account.Manage;

[Authorize]
public class ProfileModel(UserManager<ApplicationUser> userManager, SignInManager<ApplicationUser> signInManager, AccountService accounts) : PageModel
{
    [BindProperty]
    public ProfileInput Input { get; set; } = new();

    public string? Email { get; private set; }

    public IReadOnlyList<string> Roles { get; private set; } = [];

    public async Task<IActionResult> OnGetAsync()
    {
        var user = await userManager.GetUserAsync(User);
        if (user is null)
            return await ExpireSessionAsync();

        Input.DisplayName = user.DisplayName;
        await LoadProfileAsync(user);
        return Page();
    }

    public async Task<IActionResult> OnPostAsync()
    {
        var user = await userManager.GetUserAsync(User);
        if (user is null)
            return await ExpireSessionAsync();

        if (ModelState.IsValid)
        {
            switch (await accounts.UpdateDisplayNameAsync(user, Input.DisplayName))
            {
                case UpdateDisplayNameResult.Unchanged:
                    TempData["Notice"] = "Името за показване е без промяна.";
                    return RedirectToPage();
                case UpdateDisplayNameResult.Saved:
                    TempData["Notice"] = "Профилът е обновен.";
                    return RedirectToPage();
                case UpdateDisplayNameResult.Invalid:
                    ModelState.AddModelError($"{nameof(Input)}.{nameof(ProfileInput.DisplayName)}", "Въведи името на един ред.");
                    break;
                case UpdateDisplayNameResult.Failed:
                    ModelState.AddModelError(string.Empty, "Промените не бяха запазени. Презареди страницата и опитай отново.");
                    break;
            }
        }

        await LoadProfileAsync(user);
        return Page();
    }

    private async Task LoadProfileAsync(ApplicationUser user)
    {
        var profile = await accounts.GetProfileAsync(user);
        Email = profile.Email;
        Roles = profile.Roles.Select(role => role switch
        {
            "User" => "Потребител",
            "Operator" => "Оператор",
            "Organizer" => "Организатор",
            "Administrator" => "Администратор",
            _ => role
        }).ToArray();
    }

    private async Task<IActionResult> ExpireSessionAsync()
    {
        await signInManager.SignOutAsync();
        return Challenge();
    }

    public class ProfileInput
    {
        [StringLength(80, ErrorMessage = "Името за показване може да съдържа до 80 знака.")]
        public string? DisplayName { get; set; }
    }
}
