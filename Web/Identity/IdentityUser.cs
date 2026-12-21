// File: IdentityUser.cs
// Application user with profile and account-activation fields.
// Part of: Elemental Synthesis - Game Specification

using Microsoft.AspNetCore.Identity;

namespace ElementalSynthesis.Web.Identity;

/// <summary>
/// Application user class inheriting from IdentityUser.
/// </summary>
public class ApplicationUser : IdentityUser
{
    /// <summary>
    /// Gets or sets the display name for the user.
    /// </summary>
    public string? DisplayName { get; set; }

    /// <summary>
    /// Gets or sets the user's preferred game settings.
    /// </summary>
    public string? PreferredSettings { get; set; }

    /// <summary>
    /// Gets or sets the salted hash of the pending account-activation code.
    /// The code itself is never stored.
    /// </summary>
    public string? ActivationCodeHash { get; set; }

    /// <summary>
    /// Gets or sets when the pending activation code expires (UTC).
    /// </summary>
    public DateTimeOffset? ActivationCodeExpiresAt { get; set; }

    /// <summary>
    /// Gets or sets how many times the pending activation code was entered incorrectly.
    /// </summary>
    public int ActivationAttempts { get; set; }
}
