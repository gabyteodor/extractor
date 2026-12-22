// File: GameSessionManagerTests.cs
// Purpose: Verifies that each player gets an isolated, restored game state.
// Part of: Elemental Synthesis - Game Specification

using ElementalSynthesis.Application.Services;
using ElementalSynthesis.Core;
using ElementalSynthesis.Web.Services;
using NUnit.Framework;

namespace ElementalSynthesis.Web.Tests;

[TestFixture]
public class GameSessionManagerTests
{
    [Test]
    public void GetOrCreate_SameUser_ReturnsSameInstance()
    {
        var manager = new GameSessionManager(new InMemoryGameSaveStore(), new GamePersistenceStatus());

        var first = manager.GetOrCreate("user-1");
        var second = manager.GetOrCreate("user-1");

        Assert.That(second, Is.SameAs(first));
        Assert.That(manager.Count, Is.EqualTo(1));
    }

    [Test]
    public void GetOrCreate_DifferentUsers_ReturnsIsolatedInstances()
    {
        var manager = new GameSessionManager(new InMemoryGameSaveStore(), new GamePersistenceStatus());

        var first = manager.GetOrCreate("user-1");
        var second = manager.GetOrCreate("user-2");

        Assert.That(second, Is.Not.SameAs(first));

        first.Money = 42;
        Assert.That(second.Money, Is.EqualTo(GameSessionManager.StartingMoney));
    }

    [Test]
    public void GetOrCreate_NewUser_StartsWithStarterNetworkAndMoney()
    {
        var manager = new GameSessionManager(new InMemoryGameSaveStore(), new GamePersistenceStatus());

        var state = manager.GetOrCreate("user-1");

        Assert.That(state.Money, Is.EqualTo(GameSessionManager.StartingMoney));
        Assert.That(state.Grid.Count, Is.GreaterThan(0));
    }

    [Test]
    public void GetOrCreate_UserWithSave_RestoresSavedProgress()
    {
        var store = new InMemoryGameSaveStore();
        var original = new GameStateService(includeStarterNetwork: true) { Money = 777, Atoms = 12 };
        var save = original.CaptureSave();
        store.Saves["user-1"] = save;

        // A fresh manager simulates a server restart.
        var status = new GamePersistenceStatus();
        var manager = new GameSessionManager(store, status);
        var restored = manager.GetOrCreate("user-1");

        Assert.That(restored.Money, Is.EqualTo(777));
        Assert.That(restored.Atoms, Is.EqualTo(12));
        Assert.That(restored.Grid.Count, Is.EqualTo(original.Grid.Count));
        Assert.That(status.Get("user-1").LastSavedAt, Is.EqualTo(save.SavedAt));
    }

    [Test]
    public void GetOrCreate_CorruptSave_FallsBackToStarterGame()
    {
        var store = new InMemoryGameSaveStore();
        store.Saves["user-1"] = new GameSaveData
        {
            GridComponents =
            {
                new GameSaveData.ComponentData { TypeId = "NOT_A_COMPONENT" }
            }
        };
        var manager = new GameSessionManager(store, new GamePersistenceStatus());

        var state = manager.GetOrCreate("user-1");

        Assert.That(state.Money, Is.EqualTo(GameSessionManager.StartingMoney));
        Assert.That(state.Grid.Count, Is.GreaterThan(0));
    }

    [Test]
    public void TryGet_UnknownUser_ReturnsFalse()
    {
        var manager = new GameSessionManager(new InMemoryGameSaveStore(), new GamePersistenceStatus());

        Assert.That(manager.TryGet("missing", out var state), Is.False);
        Assert.That(state, Is.Null);
    }

    [Test]
    public void Snapshot_TagsEverySessionWithItsOwner()
    {
        var manager = new GameSessionManager(new InMemoryGameSaveStore(), new GamePersistenceStatus());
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
        var manager = new GameSessionManager(new InMemoryGameSaveStore(), new GamePersistenceStatus());

        Assert.Throws<ArgumentException>(() => manager.GetOrCreate(" "));
    }
}
