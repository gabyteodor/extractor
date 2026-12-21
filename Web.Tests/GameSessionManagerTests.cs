// File: GameSessionManagerTests.cs
// Purpose: Verifies that each player gets an isolated game state.
// Part of: Elemental Synthesis - Game Specification

using ElementalSynthesis.Web.Services;
using NUnit.Framework;

namespace ElementalSynthesis.Web.Tests;

[TestFixture]
public class GameSessionManagerTests
{
    [Test]
    public void GetOrCreate_SameUser_ReturnsSameInstance()
    {
        var manager = new GameSessionManager();

        var first = manager.GetOrCreate("user-1");
        var second = manager.GetOrCreate("user-1");

        Assert.That(second, Is.SameAs(first));
        Assert.That(manager.Count, Is.EqualTo(1));
    }

    [Test]
    public void GetOrCreate_DifferentUsers_ReturnsIsolatedInstances()
    {
        var manager = new GameSessionManager();

        var first = manager.GetOrCreate("user-1");
        var second = manager.GetOrCreate("user-2");

        Assert.That(second, Is.Not.SameAs(first));

        first.Money = 42;
        Assert.That(second.Money, Is.EqualTo(GameSessionManager.StartingMoney));
    }

    [Test]
    public void GetOrCreate_NewUser_StartsWithStarterNetworkAndMoney()
    {
        var manager = new GameSessionManager();

        var state = manager.GetOrCreate("user-1");

        Assert.That(state.Money, Is.EqualTo(GameSessionManager.StartingMoney));
        Assert.That(state.Grid.Count, Is.GreaterThan(0));
    }

    [Test]
    public void TryGet_UnknownUser_ReturnsFalse()
    {
        var manager = new GameSessionManager();

        Assert.That(manager.TryGet("missing", out var state), Is.False);
        Assert.That(state, Is.Null);
    }

    [Test]
    public void Snapshot_TagsEverySessionWithItsOwner()
    {
        var manager = new GameSessionManager();
        manager.GetOrCreate("user-1");
        manager.GetOrCreate("user-2");

        var snapshot = manager.Snapshot();

        Assert.That(snapshot.Select(session => session.UserId),
            Is.EquivalentTo(new[] { "user-1", "user-2" }));
        Assert.That(snapshot.All(session => session.State is not null), Is.True);
    }

    [Test]
    public void GetOrCreate_EmptyUser_Throws()
    {
        var manager = new GameSessionManager();

        Assert.Throws<ArgumentException>(() => manager.GetOrCreate(" "));
    }
}
