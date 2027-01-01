// File: Quest.cs
// Purpose: Represents one quest objective, its reward and its stored/active state.
// Part of: Elemental Synthesis - Game Specification

using System;
using System.Globalization;
using System.Linq;

namespace ElementalSynthesis.Core;

/// <summary>
/// A quest obtained from the Atlas. Quests are either stored (inactive) or
/// active (in progress). A quest is removed once completed or abandoned.
/// </summary>
public sealed class Quest
{
    /// <summary>Fixed money granted by every quest reward.</summary>
    public const double RewardBaseMoney = 10_000;

    /// <summary>Multiplier applied to the target or produced atom/compound value.</summary>
    public const int RewardValueMultiplier = 10;

    /// <summary>Stable quest identifier used by commands and the UI.</summary>
    public Guid Id { get; }

    /// <summary>The quest objective type.</summary>
    public QuestType Type { get; }

    /// <summary>
    /// The invoked number: exact nucleus number, minimum atom count, or nucleus threshold.
    /// </summary>
    public int Number { get; }

    /// <summary>
    /// Formal notation of the generated target used for display or reward valuation.
    /// Empty for atom-nucleus quests.
    /// </summary>
    public string TargetNotation { get; }

    /// <summary>Parsed target compound, or null when the quest has no target compound.</summary>
    public Compound? TargetCompound { get; }

    /// <summary>
    /// Fixed reward money for compound quests. Atom-nucleus quests use the value
    /// of the atom that completes them at completion time.
    /// </summary>
    public double RewardMoney { get; }

    /// <summary>Whether the quest has been activated and is in progress.</summary>
    public bool IsActive { get; internal set; }

    /// <summary>Whether this quest came from an Epic atlas node.</summary>
    public bool IsEpic => Type != QuestType.AtomExactNucleus;

    /// <summary>Player-facing rarity label for the quest.</summary>
    public string RarityLabel => IsEpic ? "Epic" : "Rare";

    /// <summary>Creates a quest.</summary>
    /// <param name="id">Stable identifier; an empty id is replaced by a new Guid.</param>
    /// <param name="type">Quest objective type.</param>
    /// <param name="number">Objective number (nucleus number, atom count or threshold).</param>
    /// <param name="targetNotation">Formal notation of the generated value target, when any.</param>
    /// <param name="rewardMoney">Fixed reward money for compound quests.</param>
    /// <param name="isActive">Whether the quest starts active.</param>
    public Quest(
        Guid id,
        QuestType type,
        int number,
        string? targetNotation,
        double rewardMoney,
        bool isActive = false)
    {
        if (!Enum.IsDefined(typeof(QuestType), type))
            throw new ArgumentOutOfRangeException(nameof(type), type, "Unknown quest type.");
        if (!IsValidNumber(type, number))
            throw new ArgumentOutOfRangeException(nameof(number), number, "Quest number is out of range.");

        Id = id == Guid.Empty ? Guid.NewGuid() : id;
        Type = type;
        Number = number;
        TargetNotation = targetNotation?.Trim() ?? string.Empty;
        TargetCompound = ParseTarget(TargetNotation);
        RewardMoney = double.IsFinite(rewardMoney) && rewardMoney >= RewardBaseMoney
            ? rewardMoney
            : RewardBaseMoney;
        IsActive = isActive;
    }

    /// <summary>Whether the supplied number is valid for a quest type.</summary>
    public static bool IsValidNumber(QuestType type, int number) => type switch
    {
        QuestType.AtomExactNucleus => number is >= 5 and <= 95,
        QuestType.CompoundExact => number is >= 3 and <= 32,
        QuestType.CompoundAtomCountAtLeast => number is >= 3 and <= 32,
        QuestType.CompoundAllAtomsNucleusAbove => number is >= 5 and <= 95,
        _ => false
    };

    /// <summary>Whether an atom satisfies a rare atom quest.</summary>
    public bool MatchesAtom(Atom atom)
    {
        ArgumentNullException.ThrowIfNull(atom);
        return Type == QuestType.AtomExactNucleus && atom.NucleusNumber == Number;
    }

    /// <summary>Whether a compound satisfies an epic compound quest.</summary>
    public bool MatchesCompound(Compound compound)
    {
        ArgumentNullException.ThrowIfNull(compound);

        return Type switch
        {
            QuestType.CompoundExact => compound.Atoms.Count >= 2
                && TargetCompound is not null
                && compound.SameAs(TargetCompound),
            QuestType.CompoundAtomCountAtLeast => compound.Atoms.Count >= Number,
            QuestType.CompoundAllAtomsNucleusAbove => compound.Atoms.Count >= 2
                && compound.Atoms.All(positioned => positioned.Atom.NucleusNumber > Number),
            _ => false
        };
    }

    /// <summary>
    /// Calculates the money reward. Atom-nucleus quests use the produced atom's
    /// value; compound quests use their fixed generated-target reward.
    /// </summary>
    public double CalculateReward(Atom? producedAtom = null)
    {
        if (Type == QuestType.AtomExactNucleus && producedAtom is not null)
        {
            return RewardBaseMoney
                + RewardValueMultiplier * AtomMoneyCalculator.CalculateMoney(producedAtom);
        }

        return RewardMoney;
    }

    /// <summary>Formats the quest objective for display.</summary>
    public string DescribeObjective() => Type switch
    {
        QuestType.AtomExactNucleus =>
            $"Produce an atom with nucleus number {Number}.",
        QuestType.CompoundExact =>
            $"Produce this exact {TargetCompound?.Atoms.Count ?? Number}-atom compound.",
        QuestType.CompoundAtomCountAtLeast =>
            $"Produce a compound with at least {Number} atoms.",
        QuestType.CompoundAllAtomsNucleusAbove =>
            $"Produce a compound (2+ atoms) where every atom has nucleus number over {Number}.",
        _ => string.Empty
    };

    /// <summary>Formats the quest reward for display.</summary>
    public string DescribeReward()
    {
        if (Type == QuestType.AtomExactNucleus)
        {
            return $"{RewardBaseMoney.ToString("N0", CultureInfo.InvariantCulture)} + " +
                $"{RewardValueMultiplier} × produced atom value";
        }

        return $"{RewardMoney.ToString("N0", CultureInfo.InvariantCulture)} money " +
            $"({RewardBaseMoney.ToString("N0", CultureInfo.InvariantCulture)} + " +
            $"{RewardValueMultiplier} × target value)";
    }

    /// <summary>Captures the quest for saving.</summary>
    public GameSaveData.SavedQuestData CaptureData() => new()
    {
        Id = Id,
        Type = (int)Type,
        Number = Number,
        TargetNotation = TargetNotation,
        RewardMoney = RewardMoney,
        IsActive = IsActive
    };

    /// <summary>Restores a saved quest, skipping malformed entries.</summary>
    /// <param name="data">Saved quest data.</param>
    /// <param name="quest">The restored quest, or null when invalid.</param>
    /// <returns>true when the saved quest was valid.</returns>
    public static bool TryRestore(GameSaveData.SavedQuestData? data, out Quest? quest)
    {
        quest = null;
        if (data is null) return false;
        if (!Enum.IsDefined(typeof(QuestType), data.Type)) return false;

        var type = (QuestType)data.Type;
        if (!IsValidNumber(type, data.Number)) return false;

        var notation = data.TargetNotation ?? string.Empty;
        Compound? target = null;
        if (!string.IsNullOrWhiteSpace(notation))
        {
            if (!QuestFactory.TryDecodeTarget(notation, out target)) return false;
        }

        if (type == QuestType.CompoundExact
            && (target is null || target.Atoms.Count < 2 || target.Atoms.Count != data.Number))
        {
            return false;
        }

        if (type != QuestType.AtomExactNucleus && target is null) return false;

        var reward = type == QuestType.AtomExactNucleus
            ? RewardBaseMoney
            : double.IsFinite(data.RewardMoney) && data.RewardMoney >= RewardBaseMoney
                ? data.RewardMoney
                : RewardBaseMoney + RewardValueMultiplier * AtomMoneyCalculator.CalculateMoney(target!);

        quest = new Quest(data.Id, type, data.Number, notation, reward, data.IsActive);
        return true;
    }

    private static Compound? ParseTarget(string notation) =>
        QuestFactory.TryDecodeTarget(notation, out var target) ? target : null;
}
