// File: FileGameSaveStoreTests.cs
// Purpose: Verifies per-user JSON save files and atomic persistence.
// Part of: Elemental Synthesis - Game Specification

using ElementalSynthesis.Core;
using ElementalSynthesis.Web.Services;
using Microsoft.Extensions.Logging.Abstractions;
using NUnit.Framework;

namespace ElementalSynthesis.Web.Tests;

[TestFixture]
public class FileGameSaveStoreTests
{
    private string _root = string.Empty;

    [SetUp]
    public void SetUp()
    {
        _root = Path.Combine(Path.GetTempPath(), "es-save-tests-" + Guid.NewGuid().ToString("N"));
    }

    [TearDown]
    public void TearDown()
    {
        if (Directory.Exists(_root)) Directory.Delete(_root, recursive: true);
    }

    [Test]
    public void Load_MissingUser_ReturnsNull()
    {
        Assert.That(CreateStore().Load("user-1"), Is.Null);
    }

    [Test]
    public void SaveThenLoad_RoundTripsSnapshot()
    {
        var store = CreateStore();
        var data = new GameSaveData
        {
            Money = 10,
            Atoms = 2,
            TechNodes = { new GameSaveData.TechNodeData { Id = "ee_unlock", IsPurchased = true } }
        };

        var saved = store.Save("user-1", data);
        var loaded = store.Load("user-1");

        Assert.That(saved, Is.True);
        Assert.That(File.Exists(store.GetPath("user-1")), Is.True);
        Assert.That(loaded, Is.Not.Null);
        Assert.That(loaded!.Money, Is.EqualTo(10));
        Assert.That(loaded.Atoms, Is.EqualTo(2));
        Assert.That(loaded.TechNodes[0].IsPurchased, Is.True);
    }

    [Test]
    public void Save_TwoUsers_KeepsSeparateFiles()
    {
        var store = CreateStore();
        store.Save("user-1", new GameSaveData { Money = 1 });
        store.Save("user-2", new GameSaveData { Money = 2 });

        Assert.That(store.Load("user-1")!.Money, Is.EqualTo(1));
        Assert.That(store.Load("user-2")!.Money, Is.EqualTo(2));
        Assert.That(Directory.GetFiles(_root, "*.json"), Has.Length.EqualTo(2));
    }

    [Test]
    public void Load_CorruptJson_ReturnsNull()
    {
        Directory.CreateDirectory(_root);
        File.WriteAllText(Path.Combine(_root, "user-1.json"), "{ this is not json");

        Assert.That(CreateStore().Load("user-1"), Is.Null);
    }

    [Test]
    public void Save_LeavesNoTemporaryFile()
    {
        var store = CreateStore();

        store.Save("user-1", new GameSaveData());

        Assert.That(Directory.GetFiles(_root, "*.tmp"), Is.Empty);
    }

    private FileGameSaveStore CreateStore() =>
        new(_root, NullLogger<FileGameSaveStore>.Instance);
}
