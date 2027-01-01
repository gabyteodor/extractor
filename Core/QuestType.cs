// File: QuestType.cs
// Purpose: Defines the kind of objective required by a quest.
// Part of: Elemental Synthesis - Game Specification

namespace ElementalSynthesis.Core;

/// <summary>
/// The objective type of a quest.
/// </summary>
public enum QuestType
{
    /// <summary>Produce an atom with an exact nucleus number.</summary>
    AtomExactNucleus,

    /// <summary>Produce a structurally identical compound.</summary>
    CompoundExact,

    /// <summary>Produce a compound with at least the required number of atoms.</summary>
    CompoundAtomCountAtLeast,

    /// <summary>Produce a compound whose atoms all have nucleus numbers above the threshold.</summary>
    CompoundAllAtomsNucleusAbove
}
