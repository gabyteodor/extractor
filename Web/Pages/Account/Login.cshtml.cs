// File: Login.cshtml.cs
// Purpose: Signs an activated player in.
// Part of: Elemental Synthesis - Game Specification

using System.ComponentModel.DataAnnotations;
using ElementalSynthesis.Web.Identity;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace ElementalSynthesis.Web.Pages.Account;

/// <summary>
/// Renders and handles the sign-in page.
/// </summary>
[AllowAnonymous]
public class LoginModel : PageModel
{
    private readonly SignInManager<ApplicationUser> _signInManager;
    private readonly UserManager<ApplicationUser> _userManager;

    public LoginModel(SignInManager<ApplicationUser> signInManager, UserManager<ApplicationUser> userManager)
    {
        _signInManager = signInManager;
        _userManager = userManager;
    }

    [BindProperty]
    public InputModel Input { get; set; } = new();

    [BindProperty(SupportsGet = true)]
    public string? ReturnUrl { get; set; }

    /// <summary>Shown after a successful activation redirect.</summary>
    public bool Activated { get; private set; }

    public void OnGet(string? returnUrl = null, bool activated = false)
    {
        ReturnUrl = returnUrl;
        Activated = activated;
    }

    public async Task<IActionResult> OnPostAsync()
    {
        if (!ModelState.IsValid) return Page();

        var result = await _signInManager.PasswordSignInAsync(
            Input.Email.Trim(), Input.Password, Input.RememberMe, lockoutOnFailure: true);

        if (result.Succeeded) return RedirectToLocal(ReturnUrl);

        if (result.IsLockedOut)
        {
            ModelState.AddModelError(string.Empty,
                "This account is locked after too many attempts. Try again in a few minutes.");
            return Page();
        }

        if (result.IsNotAllowed)
        {
            var user = await _userManager.FindByEmailAsync(Input.Email.Trim());
            ModelState.AddModelError(string.Empty,
                user is not null && !user.EmailConfirmed
                    ? "This account is not activated yet. Enter your activation code first."
                    : "This account cannot sign in.");
            return Page();
        }

        ModelState.AddModelError(string.Empty, "Invalid email or password.");
        return Page();
    }

    private IActionResult RedirectToLocal(string? returnUrl) =>
        !string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl)
            ? LocalRedirect(returnUrl)
            : LocalRedirect("/");

    public sealed class InputModel
    {
        [Required, EmailAddress]
        public string Email { get; set; } = string.Empty;

        [Required, DataType(DataType.Password)]
        public string Password { get; set; } = string.Empty;

        public bool RememberMe { get; set; }
    }
}
