// File: AccountActivationService.cs
// Purpose: Issues and verifies the short code that activates a new account.
// Part of: Elemental Synthesis - Game Specification

using System.Security.Cryptography;
using ElementalSynthesis.Web.Identity;
using Microsoft.AspNetCore.Identity;

namespace ElementalSynthesis.Web.Services;

/// <summary>
/// The outcome of an activation attempt.
/// </summary>
public enum ActivationOutcome
{
    /// <summary>The account is now activated.</summary>
    Success,

    /// <summary>The account was already activated.</summary>
    AlreadyActive,

    /// <summary>The email or code did not match.</summary>
    InvalidCode,

    /// <summary>The code is past its lifetime.</summary>
    Expired,

    /// <summary>Too many wrong guesses; a new code is required.</summary>
    TooManyAttempts,

    /// <summary>The account could not be updated.</summary>
    Error
}

/// <summary>
/// Result of an activation attempt, with a user-facing message.
/// </summary>
public sealed record ActivationResult(ActivationOutcome Outcome, string Message, int? AttemptsRemaining = null);

/// <summary>
/// Issues six-digit activation codes and activates accounts that present the
/// correct code. Codes are stored only as salted hashes and expire.
/// </summary>
public sealed class AccountActivationService
{
    /// <summary>How long an activation code stays valid.</summary>
    public static readonly TimeSpan CodeLifetime = TimeSpan.FromMinutes(15);

    /// <summary>Wrong guesses allowed before a new code is required.</summary>
    public const int MaxAttempts = 5;

    private readonly UserManager<ApplicationUser> _users;
    private readonly IPasswordHasher<ApplicationUser> _hasher;

    /// <summary>
    /// Creates the service.
    /// </summary>
    public AccountActivationService(
        UserManager<ApplicationUser> users,
        IPasswordHasher<ApplicationUser> hasher)
    {
        _users = users;
        _hasher = hasher;
    }

    /// <summary>
    /// Generates a new activation code for a user, stores its hash and expiry,
    /// and returns the plain code so it can be delivered to the user.
    /// </summary>
    public async Task<string> IssueCodeAsync(ApplicationUser user)
    {
        ArgumentNullException.ThrowIfNull(user);

        var code = RandomNumberGenerator.GetInt32(0, 1_000_000).ToString("D6");
        user.ActivationCodeHash = _hasher.HashPassword(user, code);
        user.ActivationCodeExpiresAt = DateTimeOffset.UtcNow.Add(CodeLifetime);
        user.ActivationAttempts = 0;

        var result = await _users.UpdateAsync(user);
        if (!result.Succeeded)
        {
            throw new InvalidOperationException(
                "Could not store the activation code: " +
                string.Join("; ", result.Errors.Select(error => error.Description)));
        }

        return code;
    }

    /// <summary>
    /// Activates an account when the code matches and has not expired.
    /// </summary>
    public async Task<ActivationResult> ActivateAsync(string email, string code)
    {
        if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(code))
        {
            return new ActivationResult(ActivationOutcome.InvalidCode,
                "Enter the email address and the six-digit activation code.");
        }

        var user = await _users.FindByEmailAsync(email.Trim());
        if (user is null)
        {
            // Same answer as a wrong code: do not reveal which emails exist.
            return new ActivationResult(ActivationOutcome.InvalidCode,
                "The activation code is invalid.");
        }

        if (user.EmailConfirmed)
        {
            return new ActivationResult(ActivationOutcome.AlreadyActive,
                "This account is already activated. You can sign in.");
        }

        if (user.ActivationCodeHash is null || user.ActivationCodeExpiresAt is null)
        {
            return new ActivationResult(ActivationOutcome.InvalidCode,
                "No activation code is pending. Request a new one.");
        }

        if (user.ActivationCodeExpiresAt < DateTimeOffset.UtcNow)
        {
            return new ActivationResult(ActivationOutcome.Expired,
                "The activation code has expired. Request a new one.");
        }

        if (user.ActivationAttempts >= MaxAttempts)
        {
            return new ActivationResult(ActivationOutcome.TooManyAttempts,
                "Too many incorrect attempts. Request a new activation code.");
        }

        var verification = _hasher.VerifyHashedPassword(user, user.ActivationCodeHash, code.Trim());
        if (verification == PasswordVerificationResult.Failed)
        {
            user.ActivationAttempts++;
            await _users.UpdateAsync(user);

            var remaining = Math.Max(0, MaxAttempts - user.ActivationAttempts);
            return new ActivationResult(ActivationOutcome.InvalidCode,
                remaining == 0
                    ? "The activation code is invalid. Request a new one."
                    : $"The activation code is invalid. {remaining} attempt(s) remaining.",
                remaining);
        }

        user.EmailConfirmed = true;
        user.ActivationCodeHash = null;
        user.ActivationCodeExpiresAt = null;
        user.ActivationAttempts = 0;

        var result = await _users.UpdateAsync(user);
        if (!result.Succeeded)
        {
            return new ActivationResult(ActivationOutcome.Error,
                "The account could not be activated. Try again.");
        }

        return new ActivationResult(ActivationOutcome.Success,
            "Account activated. You can sign in now.");
    }
}
