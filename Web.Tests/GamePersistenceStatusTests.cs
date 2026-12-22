// File: GamePersistenceStatusTests.cs
// Purpose: Verifies save/load status tracking and per-user isolation.
// Part of: Elemental Synthesis - Game Specification

using ElementalSynthesis.Web.Services;
using NUnit.Framework;

namespace ElementalSynthesis.Web.Tests;

[TestFixture]
public class GamePersistenceStatusTests
{
    [Test]
    public void BeginSave_ThenEndSave_RecordsTimeAndClearsBusy()
    {
        var status = new GamePersistenceStatus();

        status.BeginSave("user-1");
        Assert.That(status.Get("user-1").IsSaving, Is.True);
        Assert.That(status.Get("user-1").IsBusy, Is.True);

        status.EndSave("user-1", succeeded: true);

        Assert.That(status.Get("user-1").IsSaving, Is.False);
        Assert.That(status.Get("user-1").LastSavedAt, Is.Not.Null);
    }

    [Test]
    public void BeginLoad_ThenEndLoad_RecordsLoadedAndSavedTime()
    {
        var status = new GamePersistenceStatus();
        var savedAt = DateTimeOffset.UtcNow.AddMinutes(-5);

        status.BeginLoad("user-1");
        Assert.That(status.Get("user-1").IsLoading, Is.True);

        status.EndLoad("user-1", savedAt);

        var result = status.Get("user-1");
        Assert.That(result.IsLoading, Is.False);
        Assert.That(result.LastLoadedAt, Is.Not.Null);
        Assert.That(result.LastSavedAt, Is.EqualTo(savedAt));
    }

    [Test]
    public void EndLoad_WithoutSave_KeepsPreviousSaveTime()
    {
        var status = new GamePersistenceStatus();
        status.EndSave("user-1", succeeded: true);
        var savedAt = status.Get("user-1").LastSavedAt;

        status.EndLoad("user-1", null);

        Assert.That(status.Get("user-1").LastSavedAt, Is.EqualTo(savedAt));
    }

    [Test]
    public void Status_IsIsolatedPerUser()
    {
        var status = new GamePersistenceStatus();

        status.BeginSave("user-1");
        status.EndSave("user-2", succeeded: true);

        Assert.That(status.Get("user-1").IsSaving, Is.True);
        Assert.That(status.Get("user-2").IsSaving, Is.False);
        Assert.That(status.Get("user-2").LastSavedAt, Is.Not.Null);
        Assert.That(status.Get("user-1").LastSavedAt, Is.Null);
    }

    [Test]
    public void Changed_IsRaisedWithTheAffectedUserId()
    {
        var status = new GamePersistenceStatus();
        var seen = new List<string?>();
        status.Changed += (_, userId) => seen.Add(userId);

        status.BeginSave("user-1");
        status.EndSave("user-1", succeeded: true);

        Assert.That(seen, Is.EqualTo(new[] { "user-1", "user-1" }));
    }

    [Test]
    public void Get_UnknownUser_ReturnsIdleStatus()
    {
        var status = new GamePersistenceStatus();

        var result = status.Get("missing");

        Assert.That(result.IsBusy, Is.False);
        Assert.That(result.LastSavedAt, Is.Null);
        Assert.That(result.LastLoadedAt, Is.Null);
    }
}
