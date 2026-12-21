// File: Register.cshtml.cs
// Purpose: Creates an inactive account and issues its activation code.
// Part of: Elemental Synthesis - Game Specification

using System.ComponentModel.DataAnnotations;
using ElementalSynthesis.Web.Identity;
using ElementalSynthesis.Web.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace ElementalSynthesis.Web.Pages.Account;

/// <summary>
/// Creates an inactive account and issues its activation code.
/// </summary>
[AllowAnonymous]
public class RegisterModel : PageModel
{
    private readonly UserManager<ApplicationUser> _users;
    private readonly AccountActivationService _activation;
    private readonly IAccountEmailSender _emailSender;

    public RegisterModel(
        UserManager<ApplicationUser> users,
        AccountActivationService activation,
        IAccountEmailSender emailSender)
    {
        _users = users;
        _activation = activation;
        _emailSender = emailSender;
    }

    [BindProperty]
    public InputModel Input { get; set; } = new();

    public void OnGet()
    {
    }

    public async Task<IActionResult> OnPostAsync()
    {
        if (!ModelState.IsValid) return Page();

        var email = Input.Email.Trim();
        var user = new ApplicationUser
        {
            UserName = email,
            Email = email,
            DisplayName = string.IsNullOrWhiteSpace(Input.DisplayName) ? null : Input.DisplayName.Trim()
        };

        var result = await _users.CreateAsync(user, Input.Password);
        if (!result.Succeeded)
        {
            foreach (var error in result.Errors)
            {
                ModelState.AddModelError(string.Empty, error.Description);
            }

            return Page();
        }

        var code = await _activation.IssueCodeAsync(user);
        await _emailSender.SendActivationCodeAsync(user, code);

        return RedirectToPage("/Account/Activate", new { email });
    }

    public sealed class InputModel
    {
        [StringLength(40)]
        public string? DisplayName { get; set; }

        [Required, EmailAddress]
        public string Email { get; set; } = string.Empty;

        [Required, DataType(DataType.Password)]
        public string Password { get; set; } = string.Empty;

        [Required, DataType(DataType.Password), Compare(nameof(Password),
            ErrorMessage = "The passwords do not match.")]
        public string ConfirmPassword { get; set; } = string.Empty;
    }
}
