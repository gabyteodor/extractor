// File: Activate.cshtml.cs
// Purpose: Lets a player confirm an account with its six-digit activation code.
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
/// Renders and handles the activation-code page.
/// </summary>
[AllowAnonymous]
public class ActivateModel : PageModel
{
    private readonly AccountActivationService _activation;
    private readonly UserManager<ApplicationUser> _users;
    private readonly IAccountEmailSender _emailSender;
    private readonly ActivationCodeStore _codes;
    private readonly IWebHostEnvironment _environment;

    public ActivateModel(
        AccountActivationService activation,
        UserManager<ApplicationUser> users,
        IAccountEmailSender emailSender,
        ActivationCodeStore codes,
        IWebHostEnvironment environment)
    {
        _activation = activation;
        _users = users;
        _emailSender = emailSender;
        _codes = codes;
        _environment = environment;
    }

    [BindProperty]
    public InputModel Input { get; set; } = new();

    [TempData]
    public string? StatusMessage { get; set; }

    /// <summary>
    /// The most recent code, shown only in Development because no email
    /// transport is configured in this repository.
    /// </summary>
    public string? DevelopmentCode { get; private set; }

    public void OnGet(string? email = null)
    {
        if (!string.IsNullOrWhiteSpace(email)) Input.Email = email;
        ShowDevelopmentCode();
    }

    public async Task<IActionResult> OnPostAsync()
    {
        if (!ModelState.IsValid)
        {
            ShowDevelopmentCode();
            return Page();
        }

        var result = await _activation.ActivateAsync(Input.Email, Input.Code);
        if (result.Outcome == ActivationOutcome.Success)
        {
            _codes.Forget(Input.Email);
            return RedirectToPage("/Account/Login", new { activated = true });
        }

        ModelState.AddModelError(string.Empty, result.Message);
        ShowDevelopmentCode();
        return Page();
    }

    public async Task<IActionResult> OnPostResendAsync()
    {
        var email = Input.Email?.Trim();
        if (!string.IsNullOrWhiteSpace(email))
        {
            var user = await _users.FindByEmailAsync(email);
            if (user is not null && !user.EmailConfirmed)
            {
                var code = await _activation.IssueCodeAsync(user);
                await _emailSender.SendActivationCodeAsync(user, code);
            }

            // Same answer either way: do not reveal whether an account exists.
            TempData["StatusMessage"] = "If that account needs activation, a new code was sent.";
        }

        return RedirectToPage("/Account/Activate", new { email });
    }

    private void ShowDevelopmentCode()
    {
        if (_environment.IsDevelopment()) DevelopmentCode = _codes.Get(Input.Email);
    }

    public sealed class InputModel
    {
        [Required, EmailAddress]
        public string Email { get; set; } = string.Empty;

        [Required, StringLength(6, MinimumLength = 6), RegularExpression("^[0-9]{6}$",
            ErrorMessage = "The activation code is six digits.")]
        public string Code { get; set; } = string.Empty;
    }
}
