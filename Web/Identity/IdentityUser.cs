// File: IdentityUser.cs
// Simple application user class for Identity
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
}