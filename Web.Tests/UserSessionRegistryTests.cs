// File: UserSessionRegistryTests.cs
// Purpose: Verifies one active game instance per user.
// Part of: Elemental Synthesis - Game Specification

using ElementalSynthesis.Web.Services;
using Microsoft.Extensions.Logging.Abstractions;
using NUnit.Framework;

namespace ElementalSynthesis.Web.Tests;

[TestFixture]
public class UserSessionRegistryTests
{
    [Test]
    public async Task RegisterAsync_FirstCircuit_DoesNotSupersede()
    {
        var registry = CreateRegistry();
        var superseded = false;

        var result = await registry.RegisterAsync("user-1", "circuit-1", () =>
        {
            superseded = true;
            return Task.CompletedTask;
        });

        Assert.That(result, Is.False);
        Assert.That(superseded, Is.False);
        Assert.That(registry.IsActive("user-1", "circuit-1"), Is.True);
        Assert.That(registry.ActiveCount, Is.EqualTo(1));
    }

    [Test]
    public async Task RegisterAsync_SecondCircuit_SupersedesPrevious()
    {
        var registry = CreateRegistry();
        string? supersededCircuit = null;

        await registry.RegisterAsync("user-1", "circuit-1", () =>
        {
            supersededCircuit = "circuit-1";
            return Task.CompletedTask;
        });

        var result = await registry.RegisterAsync("user-1", "circuit-2", () => Task.CompletedTask);

        Assert.That(result, Is.True);
        Assert.That(supersededCircuit, Is.EqualTo("circuit-1"));
        Assert.That(registry.IsActive("user-1", "circuit-2"), Is.True);
        Assert.That(registry.IsActive("user-1", "circuit-1"), Is.False);
    }

    [Test]
    public async Task RegisterAsync_DifferentUsers_DoNotSupersede()
    {
        var registry = CreateRegistry();
        var superseded = false;

        await registry.RegisterAsync("user-1", "circuit-1", () =>
        {
            superseded = true;
            return Task.CompletedTask;
        });

        var result = await registry.RegisterAsync("user-2", "circuit-2", () => Task.CompletedTask);

        Assert.That(result, Is.False);
        Assert.That(superseded, Is.False);
        Assert.That(registry.IsActive("user-1", "circuit-1"), Is.True);
        Assert.That(registry.IsActive("user-2", "circuit-2"), Is.True);
        Assert.That(registry.ActiveCount, Is.EqualTo(2));
    }

    [Test]
    public async Task RegisterAsync_SameCircuitAgain_DoesNotSupersedeItself()
    {
        var registry = CreateRegistry();
        var superseded = false;

        await registry.RegisterAsync("user-1", "circuit-1", () =>
        {
            superseded = true;
            return Task.CompletedTask;
        });

        var result = await registry.RegisterAsync("user-1", "circuit-1", () => Task.CompletedTask);

        Assert.That(result, Is.False);
        Assert.That(superseded, Is.False);
    }

    [Test]
    public async Task Unregister_SupersededCircuit_KeepsNewerSession()
    {
        var registry = CreateRegistry();
        await registry.RegisterAsync("user-1", "circuit-1", () => Task.CompletedTask);
        await registry.RegisterAsync("user-1", "circuit-2", () => Task.CompletedTask);

        var removed = registry.Unregister("user-1", "circuit-1");

        Assert.That(removed, Is.False);
        Assert.That(registry.IsActive("user-1", "circuit-2"), Is.True);
    }

    [Test]
    public async Task Unregister_ActiveCircuit_RemovesSession()
    {
        var registry = CreateRegistry();
        await registry.RegisterAsync("user-1", "circuit-1", () => Task.CompletedTask);

        var removed = registry.Unregister("user-1", "circuit-1");

        Assert.That(removed, Is.True);
        Assert.That(registry.ActiveCount, Is.Zero);
    }

    [Test]
    public async Task RegisterAsync_SupersedeCallbackThrows_StillRegistersNewCircuit()
    {
        var registry = CreateRegistry();
        await registry.RegisterAsync("user-1", "circuit-1",
            () => throw new InvalidOperationException("boom"));

        var result = await registry.RegisterAsync("user-1", "circuit-2", () => Task.CompletedTask);

        Assert.That(result, Is.True);
        Assert.That(registry.IsActive("user-1", "circuit-2"), Is.True);
    }

    private static UserSessionRegistry CreateRegistry() =>
        new(NullLogger<UserSessionRegistry>.Instance);
}
