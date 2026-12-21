// File: AccountEmail.cs
// Purpose: Delivers activation codes; logs them until a real mail transport is configured.
// Part of: Elemental Synthesis - Game Specification

using System.Collections.Concurrent;
using ElementalSynthesis.Web.Identity;

namespace ElementalSynthesis.Web.Services;

/// <summary>
/// Sends account-related email.
/// </summary>
public interface IAccountEmailSender
{
    /// <summary>
    /// Sends an activation code to the user.
    /// </summary>
    Task SendActivationCodeAsync(ApplicationUser user, string code, CancellationToken cancellationToken = default);
}

/// <summary>
/// Remembers the most recent activation code per email so the Development
/// environment can show it on screen when no mail transport is configured.
/// Codes are kept in memory only and never exposed outside Development.
/// </summary>
public sealed class ActivationCodeStore
{
    private readonly ConcurrentDictionary<string, string> _codes =
        new(StringComparer.OrdinalIgnoreCase);

    /// <summary>Remembers a code for an email address.</summary>
    public void Remember(string email, string code) => _codes[email] = code;

    /// <summary>Gets the last code for an email address, or null.</summary>
    public string? Get(string? email) =>
        !string.IsNullOrWhiteSpace(email) && _codes.TryGetValue(email, out var code) ? code : null;

    /// <summary>Drops a code once it has been used.</summary>
    public void Forget(string email) => _codes.TryRemove(email, out _);
}

/// <summary>
/// Development email sender: writes the activation code to the log and keeps it
/// for on-screen display. Replace with an SMTP/transactional provider in production.
/// </summary>
public sealed class LoggingAccountEmailSender : IAccountEmailSender
{
    private readonly ILogger<LoggingAccountEmailSender> _logger;
    private readonly ActivationCodeStore _store;
    private readonly IWebHostEnvironment _environment;

    /// <summary>
    /// Creates the sender.
    /// </summary>
    public LoggingAccountEmailSender(
        ILogger<LoggingAccountEmailSender> logger,
        ActivationCodeStore store,
        IWebHostEnvironment environment)
    {
        _logger = logger;
        _store = store;
        _environment = environment;
    }

    /// <inheritdoc />
    public Task SendActivationCodeAsync(
        ApplicationUser user,
        string code,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(user);

        var email = user.Email ?? user.UserName ?? "(unknown)";
        if (_environment.IsDevelopment())
        {
            // Convenience for local play: the activation page can display it.
            _store.Remember(email, code);
        }

        _logger.LogInformation(
            "Account email transport is not configured. Activation code for {Email}: {Code}",
            email, code);

        return Task.CompletedTask;
    }
}
