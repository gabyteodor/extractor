// File: Codex.cs
// Purpose: Stores unique compounds that partially match the win compound.
// Part of: Elemental Synthesis - Game Specification

using System;
using System.Collections.Generic;
using System.Linq;

namespace ElementalSynthesis.Core;

/// <summary>
/// One distinct compound recorded in the player's codex, together with how many
/// times it has been discovered as a partial match.
/// </summary>
public sealed class CodexEntry
{
    /// <summary>Creates a codex entry.</summary>
    /// <param name="compound">The normalized compound.</param>
    /// <param name="foundCount">Number of times the compound has been found.</param>
    public CodexEntry(Compound compound, int foundCount = 1)
    {
        ArgumentNullException.ThrowIfNull(compound);
        Compound = compound;
        FoundCount = Math.Max(1, foundCount);
    }

    /// <summary>The normalized compound stored in this entry.</summary>
    public Compound Compound { get; }

    /// <summary>How many partial matches of this compound have been recorded.</summary>
    public int FoundCount { get; internal set; }
}

/// <summary>
/// Per-player collection of compounds that partially matched the win compound.
/// Duplicate discoveries increment the existing entry instead of adding a new one.
/// </summary>
public sealed class Codex
{
    private readonly List<CodexEntry> _entries = new();

    /// <summary>All recorded codex entries in discovery order.</summary>
    public IReadOnlyList<CodexEntry> Entries => _entries;

    /// <summary>Number of distinct compounds in the codex.</summary>
    public int Count => _entries.Count;

    /// <summary>
    /// Records a partial match. An identical existing compound increments its
    /// <see cref="CodexEntry.FoundCount"/> instead of adding a duplicate entry.
    /// </summary>
    /// <param name="compound">The compound that partially matched.</param>
    /// <returns>true when a new codex entry was added; false for a duplicate.</returns>
    public bool Add(Compound compound)
    {
        ArgumentNullException.ThrowIfNull(compound);
        var normalized = NormalizeCopy(compound);
        if (normalized.Atoms.Count == 0) return false;

        var existing = _entries.FirstOrDefault(entry => entry.Compound.SameAs(normalized));
        if (existing is not null)
        {
            existing.FoundCount++;
            return false;
        }

        _entries.Add(new CodexEntry(normalized));
        return true;
    }

    /// <summary>Clears every recorded compound.</summary>
    public void Clear() => _entries.Clear();

    /// <summary>Captures the codex for saving.</summary>
    public GameSaveData.CodexData CaptureData()
    {
        return new GameSaveData.CodexData
        {
            Entries = _entries.Select(entry => new GameSaveData.CodexEntryData
            {
                Compound = GameSaveSerializer.CaptureMatter(entry.Compound),
                FoundCount = entry.FoundCount
            }).ToList()
        };
    }

    /// <summary>
    /// Restores codex entries from a save. Missing or malformed entries are skipped.
    /// </summary>
    /// <param name="data">Saved codex data, or null for an empty codex.</param>
    public void Restore(GameSaveData.CodexData? data)
    {
        _entries.Clear();
        if (data?.Entries is null) return;

        foreach (var saved in data.Entries)
        {
            if (saved?.Compound is null || saved.Compound.Atoms is null || saved.Compound.Bonds is null) continue;

            Compound restored;
            try
            {
                restored = GameSaveSerializer.RestoreMatter(saved.Compound);
            }
            catch (Exception exception) when (exception is ArgumentException or InvalidOperationException)
            {
                continue;
            }

            if (restored.Atoms.Count == 0) continue;
            var normalized = NormalizeCopy(restored);
            var count = Math.Max(1, saved.FoundCount);
            var existing = _entries.FirstOrDefault(entry => entry.Compound.SameAs(normalized));
            if (existing is not null)
            {
                existing.FoundCount += count;
                continue;
            }

            _entries.Add(new CodexEntry(normalized, count));
        }
    }

    private static Compound NormalizeCopy(Compound compound)
    {
        var copy = new Compound(compound.Notation)
        {
            Direction = compound.Direction,
            AtomPositions = compound.AtomPositions
        };
        foreach (var atom in compound.Atoms)
            copy.Atoms.Add(new PositionedAtom(atom.Atom, atom.X, atom.Y));
        foreach (var bond in compound.Bonds)
            copy.Bonds.Add(new CompoundBond(bond.From, bond.To, bond.Strength));
        copy.Normalize();
        return copy;
    }
}
