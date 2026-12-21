// File: Logout.cshtml.cs
// Purpose: Signs the current player out.
// Part of: Elemental Synthesis - Game Specification

using ElementalSynthesis.Web.Identity;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace ElementalSynthesis.Web.Pages.Account;

/// <summary>
/// Renders the sign-out confirmation and clears the authentication cookie.
/// </summary>
[Authorize]
public class LogoutModel : PageModel
{
    private readonly SignInManager<ApplicationUser> _signInManager;

    public LogoutModel(SignInManager<ApplicationUser> signInManager)
    {
        _signInManager = signInManager;
    }

    public void OnGet()
    {
    }

    public async Task<IActionResult> OnPostAsync()
    {
        await _signInManager.SignOutAsync();
        return RedirectToPage("/Account/Login");
    }
}
