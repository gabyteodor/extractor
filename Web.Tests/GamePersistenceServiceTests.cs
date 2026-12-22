// File: GamePersistenceServiceTests.cs
// Purpose: Verifies autosave writes the latest per-user snapshot and reports status.
// Part of: Elemental Synthesis - Game Specification

using ElementalSynthesis.Application.Services;
using ElementalSynthesis.Core;
using ElementalSynthesis.Web.Services;
using Microsoft.Extensions.Logging.Abstractions;
using NUnit.Framework;

namespace ElementalSynthesis.Web.Tests;

[TestFixture]
public class GamePersistenceServiceTests
{
    [Test]
    public void SaveSession_WritesLatestSnapshot()
    {
        var store = new InMemoryGameSaveStore();
        var status = new GamePersistenceStatus();
        var manager = new GameSessionManager(store, status);
        var state = manager.GetOrCreate("user-1");
        state.Money = 321;
        var service = new GamePersistenceService(
            manager, store, status, NullLogger<GamePersistenceService>.Instance);
        var session = manager.Snapshot().Single();

        var saved = service.SaveSession(session);

        Assert.That(saved, Is.True);
        Assert.That(store.Saves["user-1"].Money, Is.EqualTo(321));
        Assert.That(status.Get("user-1").LastSavedAt, Is.Not.Null);
        Assert.That(status.Get("user-1").IsSaving, Is.False);
    }

    [Test]
    public void SaveSession_DuringWrite_StatusIsSaving()
    {
        var store = new ObservingSaveStore();
        var status = new GamePersistenceStatus();
        store.Status = status;
        var manager = new GameSessionManager(store, status);
        manager.GetOrCreate("user-1");
        var service = new GamePersistenceService(
            manager, store, status, NullLogger<GamePersistenceService>.Instance);

        service.SaveSession(manager.Snapshot().Single());

        Assert.That(store.SawSaving, Is.True);
    }

    [Test]
    public void SaveSession_StoreFails_ReturnsFalseAndDoesNotRecordSaveTime()
    {
        var status = new GamePersistenceStatus();
        var manager = new GameSessionManager(new InMemoryGameSaveStore(), status);
        manager.GetOrCreate("user-1");
        var service = new GamePersistenceService(
            manager, new FailingSaveStore(), status, NullLogger<GamePersistenceService>.Instance);

        var saved = service.SaveSession(manager.Snapshot().Single());

        Assert.That(saved, Is.False);
        Assert.That(status.Get("user-1").LastSavedAt, Is.Null);
        Assert.That(status.Get("user-1").IsSaving, Is.False);
    }

    private sealed class FailingSaveStore : IGameSaveStore
    {
        public GameSaveData? Load(string userId) => null;

        public bool Save(string userId, GameSaveData data) => false;
    }

    private sealed class ObservingSaveStore : IGameSaveStore
    {
        public GamePersistenceStatus? Status { get; set; }

        public bool SawSaving { get; private set; }

        public GameSaveData? Load(string userId) => null;

        public bool Save(string userId, GameSaveData data)
        {
            SawSaving = Status is not null && Status.Get(userId).IsSaving;
            return true;
        }
    }
}
