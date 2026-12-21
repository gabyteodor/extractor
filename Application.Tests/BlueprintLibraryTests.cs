// File: BlueprintLibraryTests.cs
// Purpose: Tests for the shared blueprint library and its persistence.
// Part of: Elemental Synthesis - Game Specification

using System;
using System.IO;
using ElementalSynthesis.Application.Services;
using ElementalSynthesis.Core;

namespace ElementalSynthesis.Application.Tests;

[TestFixture]
public class BlueprintLibraryTests
{
    private string _path = string.Empty;

    [SetUp]
    public void SetUp() =>
        _path = Path.Combine(Path.GetTempPath(), $"elemental-library-{Guid.NewGuid():N}.json");

    [TearDown]
    public void TearDown()
    {
        if (File.Exists(_path)) File.Delete(_path);
    }

    private static Blueprint Sample(string name = "Sample") =>
        new(name, new[] { new BlueprintComponent(new ElectronEmitter((0, 0)), 0, 0) });

    [Test]
    public void TrySave_NewBlueprint_AddsItAndRaisesChanged()
    {
        var library = new BlueprintLibrary();
        var raised = 0;
        library.Changed += (_, _) => raised++;

        var saved = library.TrySave(Sample("Mine"), out var error);

        Assert.That(saved, Is.True, error);
        Assert.That(library.Blueprints, Has.Count.EqualTo(1));
        Assert.That(library.Find("mine")?.Name, Is.EqualTo("Mine"));
        Assert.That(raised, Is.EqualTo(1));
    }

    [Test]
    public void TrySave_DuplicateNameIgnoringCase_RejectsWithoutOverwriting()
    {
        var library = new BlueprintLibrary();
        Assert.That(library.TrySave(Sample("Mine"), out _), Is.True);

        var saved = library.TrySave(Sample("mine"), out var error);

        Assert.That(saved, Is.False);
        Assert.That(error, Does.Contain("already exists"));
        Assert.That(library.Blueprints, Has.Count.EqualTo(1));
        Assert.That(library.Blueprints[0].Name, Is.EqualTo("Mine"));
    }

    [Test]
    public void Blueprint_WhitespaceName_Throws()
    {
        Assert.Throws<ArgumentException>(() => Sample("   "));
    }

    [Test]
    public void TrySave_NoComponents_Rejects()
    {
        var library = new BlueprintLibrary();

        var saved = library.TrySave(new Blueprint("Empty"), out var error);

        Assert.That(saved, Is.False);
        Assert.That(error, Does.Contain("no components"));
        Assert.That(library.Blueprints, Is.Empty);
    }

    [Test]
    public void TrySave_WithFilePath_PersistsAndReloads()
    {
        var library = new BlueprintLibrary(_path);
        Assert.That(library.TrySave(Sample("Persisted"), out var error), Is.True, error);

        var reloaded = new BlueprintLibrary(_path);

        Assert.That(reloaded.Blueprints, Has.Count.EqualTo(1));
        Assert.That(reloaded.Blueprints[0].Name, Is.EqualTo("Persisted"));
        Assert.That(reloaded.Blueprints[0].Components[0].Template, Is.InstanceOf<ElectronEmitter>());
    }

    [Test]
    public void TrySave_UnwritablePath_RejectsAndKeepsNothing()
    {
        var blockingFile = Path.Combine(Path.GetTempPath(), $"elemental-blocking-{Guid.NewGuid():N}");
        File.WriteAllText(blockingFile, "not a directory");
        try
        {
            var library = new BlueprintLibrary(Path.Combine(blockingFile, "blueprints.json"));

            var saved = library.TrySave(Sample(), out var error);

            Assert.That(saved, Is.False);
            Assert.That(error, Does.Contain("disk"));
            Assert.That(library.Blueprints, Is.Empty);
        }
        finally
        {
            File.Delete(blockingFile);
        }
    }
}
