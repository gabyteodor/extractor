// File: FakeAuthenticationStateProvider.cs
// Purpose: Test double for the Blazor authentication state.
// Part of: Elemental Synthesis - Game Specification

using System.Security.Claims;
using Microsoft.AspNetCore.Components.Authorization;

namespace ElementalSynthesis.Web.Tests;

internal sealed class FakeAuthenticationStateProvider : AuthenticationStateProvider
{
    private readonly AuthenticationState _state;

    public FakeAuthenticationStateProvider(ClaimsPrincipal user)
    {
        _state = new AuthenticationState(user);
    }

    public override Task<AuthenticationState> GetAuthenticationStateAsync() =>
        Task.FromResult(_state);

    public static ClaimsPrincipal CreateUser(string? userId)
    {
        var identity = userId is null
            ? new ClaimsIdentity()
            : new ClaimsIdentity(
                new[] { new Claim(ClaimTypes.NameIdentifier, userId) },
                authenticationType: "Test");

        return new ClaimsPrincipal(identity);
    }
}
