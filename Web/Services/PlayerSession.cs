// File: PlayerSession.cs
// Purpose: Circuit-scoped handle for the single active instance of a player.
// Part of: Elemental Synthesis - Game Specification

using System.Security.Claims;
using Microsoft.AspNetCore.Components.Authorization;

namespace ElementalSynthesis.Web.Services;

/// <summary>
/// Represents this circuit's claim on the signed-in user's single game
/// instance. A newer circuit supersedes this one and raises
/// <see cref="Superseded"/> so the UI can leave the game.
/// </summary>
public sealed class PlayerSession : IAsyncDisposable
{
    private readonly UserSessionRegistry _registry;
    private readonly AuthenticationStateProvider _authentication;
    private string? _userId;
    private string? _circuitId;
    private bool _started;
    private volatile bool _superseded;

    /// <summary>
    /// Creates the session handle.
    /// </summary>
    public PlayerSession(UserSessionRegistry registry, AuthenticationStateProvider authentication)
    {
        _registry = registry;
        _authentication = authentication;
    }

    /// <summary>
    /// Raised when another circuit takes over the user's instance.
    /// The handler may run on a different circuit's thread.
    /// </summary>
    public event EventHandler? Superseded;

    /// <summary>
    /// Whether a newer circuit has taken over this session.
    /// </summary>
    public bool IsSuperseded => _superseded;

    /// <summary>
    /// Registers this circuit as the user's active instance. Safe to call once.
    /// </summary>
    public async Task StartAsync(string circuitId)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(circuitId);

        if (_started) return;
        _started = true;

        var state = await _authentication.GetAuthenticationStateAsync();
        var userId = state.User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrEmpty(userId)) return;

        _userId = userId;
        _circuitId = circuitId;

        await _registry.RegisterAsync(userId, circuitId, () =>
        {
            _superseded = true;
            Superseded?.Invoke(this, EventArgs.Empty);
            return Task.CompletedTask;
        });
    }

    /// <summary>
    /// Releases this circuit's claim if it is still the active one.
    /// </summary>
    public ValueTask DisposeAsync()
    {
        if (_userId is not null && _circuitId is not null)
        {
            _registry.Unregister(_userId, _circuitId);
        }

        return ValueTask.CompletedTask;
    }
}
