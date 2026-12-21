// File: PlayerSessionTests.cs
// Purpose: Verifies the circuit-scoped single-instance session.
// Part of: Elemental Synthesis - Game Specification

using ElementalSynthesis.Web.Services;
using Microsoft.Extensions.Logging.Abstractions;
using NUnit.Framework;

namespace ElementalSynthesis.Web.Tests;

[TestFixture]
public class PlayerSessionTests
{
    [Test]
    public async Task StartAsync_SecondCircuit_MarksFirstSuperseded()
    {
        var registry = CreateRegistry();
        var authentication = new FakeAuthenticationStateProvider(
            FakeAuthenticationStateProvider.CreateUser("user-1"));
        var first = new PlayerSession(registry, authentication);
        var second = new PlayerSession(registry, authentication);

        await first.StartAsync("circuit-1");
        var supersededRaised = false;
        first.Superseded += (_, _) => supersededRaised = true;

        await second.StartAsync("circuit-2");

        Assert.That(first.IsSuperseded, Is.True);
        Assert.That(second.IsSuperseded, Is.False);
        Assert.That(supersededRaised, Is.True);
        Assert.That(registry.IsActive("user-1", "circuit-2"), Is.True);
    }

    [Test]
    public async Task StartAsync_AnonymousUser_DoesNotRegister()
    {
        var registry = CreateRegistry();
        var authentication = new FakeAuthenticationStateProvider(
            FakeAuthenticationStateProvider.CreateUser(null));
        var session = new PlayerSession(registry, authentication);

        await session.StartAsync("circuit-1");

        Assert.That(registry.ActiveCount, Is.Zero);
        Assert.That(session.IsSuperseded, Is.False);
    }

    [Test]
    public async Task StartAsync_IsIdempotent()
    {
        var registry = CreateRegistry();
        var authentication = new FakeAuthenticationStateProvider(
            FakeAuthenticationStateProvider.CreateUser("user-1"));
        var session = new PlayerSession(registry, authentication);

        await session.StartAsync("circuit-1");
        await session.StartAsync("circuit-2");

        Assert.That(registry.IsActive("user-1", "circuit-1"), Is.True);
        Assert.That(registry.IsActive("user-1", "circuit-2"), Is.False);
    }

    [Test]
    public async Task DisposeAsync_ActiveSession_Unregisters()
    {
        var registry = CreateRegistry();
        var authentication = new FakeAuthenticationStateProvider(
            FakeAuthenticationStateProvider.CreateUser("user-1"));
        var session = new PlayerSession(registry, authentication);
        await session.StartAsync("circuit-1");

        await session.DisposeAsync();

        Assert.That(registry.ActiveCount, Is.Zero);
    }

    [Test]
    public async Task DisposeAsync_SupersededSession_KeepsNewerSession()
    {
        var registry = CreateRegistry();
        var authentication = new FakeAuthenticationStateProvider(
            FakeAuthenticationStateProvider.CreateUser("user-1"));
        var first = new PlayerSession(registry, authentication);
        var second = new PlayerSession(registry, authentication);
        await first.StartAsync("circuit-1");
        await second.StartAsync("circuit-2");

        await first.DisposeAsync();

        Assert.That(registry.IsActive("user-1", "circuit-2"), Is.True);
    }

    private static UserSessionRegistry CreateRegistry() =>
        new(NullLogger<UserSessionRegistry>.Instance);
}
