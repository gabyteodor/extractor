// File: QuestFactory.cs
// Purpose: Generates Atlas quests, encodes/decodes quest prize details and builds rewards.
// Part of: Elemental Synthesis - Game Specification

using System;

namespace ElementalSynthesis.Core;

/// <summary>
/// Creates Rare atom quests and Epic compound quests from random rolls and
/// encodes quest definitions into Atlas prize details.
/// </summary>
public static class QuestFactory
{
    /// <summary>Minimum exact nucleus number / nucleus threshold.</summary>
    public const int MinNucleusNumber = 5;

    /// <summary>Maximum exact nucleus number / nucleus threshold.</summary>
    public const int MaxNucleusNumber = 95;

    /// <summary>Minimum compound atom count / threshold.</summary>
    public const int MinCompoundAtoms = 3;

    /// <summary>Maximum compound atom count / threshold.</summary>
    public const int MaxCompoundAtoms = 32;

    /// <summary>Creates a quest for the given Atlas rarity.</summary>
    /// <param name="rarity">Rare creates an atom quest; Epic creates a compound quest.</param>
    /// <param name="rng">Random source.</param>
    public static Quest CreateForRarity(AtlasRarity rarity, Random rng)
    {
        ArgumentNullException.ThrowIfNull(rng);
        return rarity switch
        {
            AtlasRarity.Rare => CreateAtomQuest(rng),
            AtlasRarity.Epic => CreateCompoundQuest(rng),
            _ => throw new ArgumentException("Quests are only generated for Rare or Epic nodes.", nameof(rarity))
        };
    }

    /// <summary>Creates a rare atom quest with an exact nucleus number in 5–95.</summary>
    public static Quest CreateAtomQuest(Random rng)
    {
        ArgumentNullException.ThrowIfNull(rng);
        var number = rng.Next(MinNucleusNumber, MaxNucleusNumber + 1);
        return new Quest(Guid.NewGuid(), QuestType.AtomExactNucleus, number, null, Quest.RewardBaseMoney);
    }

    /// <summary>Creates one of the three random epic compound quest types.</summary>
    public static Quest CreateCompoundQuest(Random rng)
    {
        ArgumentNullException.ThrowIfNull(rng);

        switch (rng.Next(3))
        {
            case 0:
            {
                var atomCount = rng.Next(MinCompoundAtoms, MaxCompoundAtoms + 1);
                var target = RandomCompoundFactory.Create(atomCount, rng);
                return new Quest(
                    Guid.NewGuid(),
                    QuestType.CompoundExact,
                    atomCount,
                    EncodeTarget(target),
                    FixedReward(target));
            }
            case 1:
            {
                var atomCount = rng.Next(MinCompoundAtoms, MaxCompoundAtoms + 1);
                var target = RandomCompoundFactory.Create(atomCount, rng);
                return new Quest(
                    Guid.NewGuid(),
                    QuestType.CompoundAtomCountAtLeast,
                    atomCount,
                    EncodeTarget(target),
                    FixedReward(target));
            }
            default:
            {
                var threshold = rng.Next(MinNucleusNumber, MaxNucleusNumber + 1);
                var nucleus = rng.Next(threshold + 1, 100);
                var target = new Compound(new Atom(
                    rng.Next(0, 5),
                    rng.Next(0, 5),
                    rng.Next(0, 5),
                    rng.Next(0, 5),
                    nucleus));
                return new Quest(
                    Guid.NewGuid(),
                    QuestType.CompoundAllAtomsNucleusAbove,
                    threshold,
                    EncodeTarget(target),
                    FixedReward(target));
            }
        }
    }

    /// <summary>Encodes a quest definition into an Atlas prize detail string.</summary>
    public static string EncodeDetail(Quest quest)
    {
        ArgumentNullException.ThrowIfNull(quest);
        return quest.Type switch
        {
            QuestType.AtomExactNucleus => $"atom|{quest.Number}",
            QuestType.CompoundExact => $"exact|{quest.Number}|{quest.TargetNotation}",
            QuestType.CompoundAtomCountAtLeast => $"count|{quest.Number}|{quest.TargetNotation}",
            QuestType.CompoundAllAtomsNucleusAbove => $"above|{quest.Number}|{quest.TargetNotation}",
            _ => throw new ArgumentOutOfRangeException(nameof(quest), "Unknown quest type.")
        };
    }

    /// <summary>Decodes a quest definition from an Atlas prize detail string.</summary>
    /// <param name="detail">Encoded quest detail.</param>
    /// <param name="quest">The decoded quest, or null when invalid.</param>
    /// <returns>true when the detail contains a valid quest.</returns>
    public static bool TryDecodeDetail(string? detail, out Quest? quest)
    {
        quest = null;
        if (string.IsNullOrWhiteSpace(detail)) return false;

        var parts = detail.Split(new[] { '|' }, 3, StringSplitOptions.None);
        var token = parts[0].Trim();
        if (token == "atom")
        {
            if (parts.Length != 2 || !int.TryParse(parts[1], out var number)) return false;
            if (!Quest.IsValidNumber(QuestType.AtomExactNucleus, number)) return false;
            quest = new Quest(
                Guid.NewGuid(),
                QuestType.AtomExactNucleus,
                number,
                null,
                Quest.RewardBaseMoney);
            return true;
        }

        if (token is not ("exact" or "count" or "above")) return false;
        if (parts.Length != 3 || !int.TryParse(parts[1], out var value)) return false;

        var type = token switch
        {
            "exact" => QuestType.CompoundExact,
            "count" => QuestType.CompoundAtomCountAtLeast,
            _ => QuestType.CompoundAllAtomsNucleusAbove
        };
        if (!Quest.IsValidNumber(type, value)) return false;

        var notation = parts[2].Trim();
        if (!TryDecodeTarget(notation, out var target) || target is null) return false;
        if (type == QuestType.CompoundExact && target.Atoms.Count != value) return false;

        quest = new Quest(
            Guid.NewGuid(),
            type,
            value,
            notation,
            FixedReward(target));
        return true;
    }

    /// <summary>Encodes a target compound, including single-atom targets, for storage.</summary>
    public static string EncodeTarget(Compound target)
    {
        ArgumentNullException.ThrowIfNull(target);
        if (target.Atoms.Count == 1)
        {
            var atom = target.Atoms[0].Atom;
            return $"atom:{atom.Top},{atom.Right},{atom.Bottom},{atom.Left},{atom.NucleusNumber}";
        }

        return CompoundFormalNotation.ToNotation(target);
    }

    /// <summary>Decodes a target compound encoded by <see cref="EncodeTarget"/>.</summary>
    public static bool TryDecodeTarget(string? notation, out Compound? target)
    {
        target = null;
        if (string.IsNullOrWhiteSpace(notation)) return false;
        var trimmed = notation.Trim();

        if (trimmed.StartsWith("atom:", StringComparison.Ordinal))
        {
            var parts = trimmed.Substring(5).Split(',');
            if (parts.Length != 5) return false;
            if (!int.TryParse(parts[0], out var top)
                || !int.TryParse(parts[1], out var right)
                || !int.TryParse(parts[2], out var bottom)
                || !int.TryParse(parts[3], out var left)
                || !int.TryParse(parts[4], out var nucleus))
            {
                return false;
            }

            if (top is < 0 or > 4 || right is < 0 or > 4 || bottom is < 0 or > 4
                || left is < 0 or > 4 || nucleus is < 1 or > 99)
            {
                return false;
            }

            target = new Compound(new Atom(top, right, bottom, left, nucleus));
            return true;
        }

        var parsed = CompoundFormalNotation.TryParse(trimmed);
        if (!parsed.Success || parsed.Compound is null) return false;
        target = parsed.Compound;
        return true;
    }

    private static double FixedReward(Compound target) =>
        Quest.RewardBaseMoney + Quest.RewardValueMultiplier * AtomMoneyCalculator.CalculateMoney(target);
}
