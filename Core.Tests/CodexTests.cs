// File: CodexTests.cs
// Purpose: Unit tests for the Codex collection and its save round-trip.
// Part of: Elemental Synthesis - Game Specification

using ElementalSynthesis.Core;
using NUnit.Framework;

namespace ElementalSynthesis.Core.Tests;

[TestFixture]
public class CodexTests
{
    private static Compound Chain(int length, int offsetX = 0)
    {
        var compound = new Compound("*-*");
        for (var index = 0; index < length; index++)
        {
            var right = index < length - 1 ? 1 : 0;
            var left = index > 0 ? 1 : 0;
            compound.Atoms.Add(new PositionedAtom(
                new Atom(0, right, 0, left, 1), offsetX + index, 0));
            if (index > 0)
                compound.Bonds.Add(new CompoundBond((offsetX + index - 1, 0), (offsetX + index, 0), 1));
        }
        return compound;
    }

    [Test]
    public void Add_NewCompound_AddsNormalizedEntry()
    {
        var codex = new Codex();

        var added = codex.Add(Chain(3, offsetX: 7));

        Assert.That(added, Is.True);
        Assert.That(codex.Count, Is.EqualTo(1));
        Assert.That(codex.Entries[0].FoundCount, Is.EqualTo(1));
        Assert.That(codex.Entries[0].Compound.Atoms[0].X, Is.Zero);
    }

    [Test]
    public void Add_DuplicateCompound_IncrementsFoundCount()
    {
        var codex = new Codex();
        codex.Add(Chain(3));

        var added = codex.Add(Chain(3, offsetX: 20));

        Assert.That(added, Is.False);
        Assert.That(codex.Count, Is.EqualTo(1));
        Assert.That(codex.Entries[0].FoundCount, Is.EqualTo(2));
    }

    [Test]
    public void Add_DifferentCompound_AddsSecondEntry()
    {
        var codex = new Codex();
        codex.Add(Chain(3));
        codex.Add(Chain(4));

        Assert.That(codex.Count, Is.EqualTo(2));
    }

    [Test]
    public void CaptureData_Restore_PreservesCompoundsAndCounts()
    {
        var codex = new Codex();
        codex.Add(Chain(3));
        codex.Add(Chain(3));
        codex.Add(Chain(4));
        var saved = codex.CaptureData();

        var json = GameSaveSerializer.Serialize(new GameSaveData { Codex = saved });
        var loaded = GameSaveSerializer.Deserialize(json)!;
        var restored = new Codex();

        restored.Restore(loaded.Codex);

        Assert.That(restored.Count, Is.EqualTo(2));
        Assert.That(restored.Entries[0].Compound.SameAs(Chain(3)), Is.True);
        Assert.That(restored.Entries[0].FoundCount, Is.EqualTo(2));
        Assert.That(restored.Entries[1].Compound.SameAs(Chain(4)), Is.True);
        Assert.That(restored.Entries[1].FoundCount, Is.EqualTo(1));
    }

    [Test]
    public void Restore_OldSaveWithoutCodex_StartsEmpty()
    {
        var loaded = GameSaveSerializer.Deserialize("{\"version\":1}")!;
        var codex = new Codex();
        codex.Add(Chain(3));

        codex.Restore(loaded.Codex);

        Assert.That(codex.Count, Is.Zero);
    }

    [Test]
    public void Restore_EmptyEntry_IsSkipped()
    {
        var data = new GameSaveData.CodexData
        {
            Entries =
            {
                new GameSaveData.CodexEntryData { Compound = new GameSaveData.MatterData() }
            }
        };
        var codex = new Codex();

        codex.Restore(data);

        Assert.That(codex.Count, Is.Zero);
    }
}
