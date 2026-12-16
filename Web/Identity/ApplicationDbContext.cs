// File: ApplicationDbContext.cs
// Database context for Identity configuration.
// Part of: Elemental Synthesis - Game Specification

using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using ElementalSynthesis.Web.Identity;

namespace ElementalSynthesis.Web.Identity;

/// <summary>
/// Database context for Identity configuration.
/// </summary>
public class ApplicationDbContext : IdentityDbContext<ApplicationUser>
{
    /// <summary>
    /// Initializes a new instance of the <see cref="ApplicationDbContext"/> class.
    /// </summary>
    /// <param name="options">The options for the database context.</param>
    public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
        : base(options)
    {
    }
}