// File: PlayerContext.cs
// Purpose: Resolves the signed-in player for the current request or circuit.
// Part of: Elemental Synthesis - Game Specification

using System.Security.Claims;
using Microsoft.AspNetCore.Components.Authorization;

namespace ElementalSynthesis.Web.Services;

/// <summary>
/// Identifies the player that owns the current scope. During prerendering the
/// user comes from the HTTP context; inside a Blazor circuit it comes from the
/// circuit's authentication state. The value is cached for the scope lifetime.
/// </summary>
public sealed class PlayerContext
{
    private readonly AuthenticationStateProvider _authentication;
    private readonly IHttpContextAccessor _httpContextAccessor;
    private string? _userId;

    /// <summary>
    /// Creates the player context.
    /// </summary>
    public PlayerContext(
        AuthenticationStateProvider authentication,
        IHttpContextAccessor httpContextAccessor)
    {
        _authentication = authentication;
        _httpContextAccessor = httpContextAccessor;
    }

    /// <summary>
    /// The Identity user id of the signed-in player.
    /// </summary>
    public string UserId => _userId ??= ResolveUserId();

    private string ResolveUserId()
    {
        var user = _httpContextAccessor.HttpContext?.User;

        if (user?.Identity?.IsAuthenticated != true)
        {
            var stateTask = _authentication.GetAuthenticationStateAsync();
            if (!stateTask.IsCompleted)
            {
                throw new InvalidOperationException(
                    "The authentication state is not available yet for this connection.");
            }

            user = stateTask.GetAwaiter().GetResult().User;
        }

        var userId = user?.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrEmpty(userId))
        {
            throw new InvalidOperationException(
                "A signed-in player is required to access game state.");
        }

        return userId;
    }
}
