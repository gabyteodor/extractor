// File: AtomRequirement.cs
// Purpose: Describes one atom input needed by a schematic per use.
// Spec: Section 10.2 - Schematic requirements
// Part of: Elemental Synthesis - Game Specification

using System;

namespace ElementalSynthesis.Core;

/// <summary>
/// One atom shape that a schematic expects from outside its own component
/// arrangement. The electron areas are ordered top, right, bottom and left.
/// </summary>
public sealed record AtomRequirement
{
    /// <summary>
    /// Creates an atom requirement.
    /// </summary>
    /// <param name="nucleusNumber">Nucleus number (1-99).</param>
    /// <param name="top">Electrons required on the top area.</param>
    /// <param name="right">Electrons required on the right area.</param>
    /// <param name="bottom">Electrons required on the bottom area.</param>
    /// <param name="left">Electrons required on the left area.</param>
    /// <param name="count">How many atoms of this shape are needed per use.</param>
    public AtomRequirement(
        int nucleusNumber,
        int top = 0,
        int right = 0,
        int bottom = 0,
        int left = 0,
        int count = 1)
    {
        NucleusNumber = Math.Clamp(nucleusNumber, 1, 99);
        Top = Math.Clamp(top, 0, 4);
        Right = Math.Clamp(right, 0, 4);
        Bottom = Math.Clamp(bottom, 0, 4);
        Left = Math.Clamp(left, 0, 4);
        Count = Math.Max(1, count);
    }

    /// <summary>The required nucleus number.</summary>
    public int NucleusNumber { get; }

    /// <summary>Electrons required on the top area.</summary>
    public int Top { get; }

    /// <summary>Electrons required on the right area.</summary>
    public int Right { get; }

    /// <summary>Electrons required on the bottom area.</summary>
    public int Bottom { get; }

    /// <summary>Electrons required on the left area.</summary>
    public int Left { get; }

    /// <summary>How many atoms of this shape are needed per use.</summary>
    public int Count { get; }

    /// <summary>The atom notation, for example <c>7(2,0,0,0)</c>.</summary>
    public string Notation => $"{NucleusNumber}({Top},{Right},{Bottom},{Left})";

    /// <summary>A display string including the count when it is greater than one.</summary>
    public string Display => Count > 1 ? $"{Count}x {Notation}" : Notation;
}
