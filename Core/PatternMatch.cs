// File: PatternMatch.cs
// Purpose: Win condition component (Pattern Match).
// Checks if a compound matches a winning pattern.
// Spec: Section 17 - Win Condition / Section 4.9 Compound Filters
// Part of: Elemental Synthesis - Game Specification

using System;
using System.Collections.Generic;
using ElementalSynthesis.Core;

namespace ElementalSynthesis.Core;

/// <summary>
/// Represents a pattern to match for the win condition.
/// </summary>
public enum PatternType
{
    /// <summary>
    /// Nucleus number pattern: compound contains atom with target nucleus number.
    /// </summary>
    NucleusPattern,

    /// <summary>
    /// Electron count pattern: total electrons in compound matches target.
    /// </summary>
    ElectronPattern,

    /// <summary>
    /// Shape pattern: compound grid footprint matches target dimensions.
    /// </summary>
    ShapePattern,

    /// <summary>
    /// Cyclic pattern: compound contains a cycle/loop.
    /// </summary>
    CyclicPattern,

    /// <summary>
    /// Bound pattern: electron bound count matches target.
    /// </summary>
    BoundPattern
}

/// <summary>
/// Pattern Match component that evaluates win conditions.
/// </summary>
public class PatternMatch : Component
{
    /// <summary>
    /// The type of pattern to check.
    /// </summary>
    public PatternType PatternType { get; }

    /// <summary>
    /// The target value for the pattern check.
    /// </summary>
    public int TargetValue { get; }

    /// <summary>
    /// Creates a new PatternMatch component.
    /// </summary>
    /// <param "patternType">The type of pattern to check.</param>
    /// <param "targetValue">The target value for the pattern.</param>
    /// <param "position">The grid position.</param>
    /// <param "rotation">The rotation in degrees.</param>
    public PatternMatch(PatternType patternType, int targetValue, (int X, int Y) position, int rotation = 0)
        : base("PM", 25, position, rotation,
            inputs: (0, 0, 0, 0), // No inputs - self-contained win check
            outputs: (0, 0, 0, 0), // No outputs
            maxConnectors: 0)
    {
        TypeId = "PM";
        Tier = 25;
        PatternType = patternType;
        TargetValue = targetValue;
        State = ComponentState.Idle;
    }

    /// <summary>
    /// Evaluates whether the win condition is met for the given compound.
    /// </summary>
    /// <param "compound">The compound to evaluate.</param>
    /// <returns>true if the win condition is satisfied.</returns>
    public bool CheckWin(Compound compound)
    {
        switch (PatternType)
        {
            case PatternType.NucleusPattern:
                // Win if compound contains an atom with the target nucleus number
                // Since Compound doesn't directly expose individual atoms,
                // we check the notation for the target nucleus number
                var notationNorm = compound.Notation.Replace(" ", "").ToLowerInvariant();
                var targetStr = TargetValue.ToString().ToLowerInvariant();

                // Check if notation contains the target nucleus number as a standalone number
                int pos = notationNorm.IndexOf(targetStr);
                while (pos >= 0)
                {
                    // Verify it's a standalone number (not part of larger number)
                    bool validPosition = true;
                    if (pos > 0 && char.IsDigit(notationNorm[pos - 1]))
                    {
                        validPosition = false;
                    }
                    if (pos + targetStr.Length < notationNorm.Length && char.IsDigit(notationNorm[pos + targetStr.Length]))
                    {
                        validPosition = false;
                    }

                    if (validPosition)
                    {
                        return true;
                    }

                    pos = notationNorm.IndexOf(targetStr, pos + 1);
                }
                return false;

            case PatternType.ElectronPattern:
                // Win if total electron count in compound matches target
                // Estimate based on notation - for a 2-atom compound with *-* or | |,
                // each atom can have 0-4 electrons per area = 0-16 per atom = 0-32 total
                // Simple estimation: check if target is reasonable range
                // For now, return false - full implementation would track actual electron counts
                return false;

            case PatternType.ShapePattern:
                // Win if compound footprint matches target dimensions
                int width = 1, height = 1;
                var normalized = compound.Notation.Replace(" ", "").ToLowerInvariant();

                if (normalized == "*-*" || normalized == "* *" || normalized == "| |" || normalized == "||")
                {
                    // 2-atom compound
                    if (normalized == "*-*" || normalized == "* *")
                    {
                        width = 2;
                        height = 1;
                    }
                    else if (normalized == "| |" || normalized == "||")
                    {
                        width = 1;
                        height = 2;
                    }
                }

                return width == TargetValue && height == TargetValue;

            case PatternType.CyclicPattern:
                // Win if compound contains a cycle
                // Simple linear compounds (*-*, | |) are not cyclic
                // More complex would need full structure tracking
                return false;

            case PatternType.BoundPattern:
                // Win if electron bound count matches target
                // For now, return false - would need actual electron count tracking
                return false;

            default:
                return false;
        }
    }

    /// <summary>
    /// Updates the component state (called per game tick).
    /// </summary>
    /// <param "elapsedSeconds">Time elapsed since last update.</param>
    public void Update(double elapsedSeconds)
    {
        // PatternMatch doesn't have continuous production
        State = ComponentState.Idle;
    }

    public override string ToString()
    {
        return $"PatternMatch(Pattern={PatternType}, Target={TargetValue}, Tier={Tier})";
    }
}