// File: WinCondition.cs
// Purpose: Holds the server-wide win compound shared by every player's Pattern Match components.
// Spec: Section 7 - Goal & Progression
// Part of: Elemental Synthesis - Game Specification

using System;

namespace ElementalSynthesis.Core;

/// <summary>
/// The win compound for the whole server. There is one instance per server and it is
/// shared by all players; it will be configured when target synthesis is implemented.
/// </summary>
public class WinCondition
{
    /// <summary>
    /// Gets or sets the compound a player must produce to win, or null when not configured.
    /// </summary>
    public Compound? TargetCompound { get; set; }

    /// <summary>
    /// Whether a win compound has been configured.
    /// </summary>
    public bool IsConfigured => TargetCompound is not null;

    /// <summary>
    /// Creates a win condition from formal compound notation.
    /// </summary>
    /// <param name="notation">Formal notation, e.g. <c>{ ((0,0) 1 156), (( )) }</c>.</param>
    /// <returns>A configured win condition.</returns>
    /// <exception cref="ArgumentException">Thrown when the notation is invalid.</exception>
    public static WinCondition FromNotation(string notation)
    {
        var result = CompoundFormalNotation.TryParse(notation);
        if (!result.Success || result.Compound is null)
            throw new ArgumentException(
                "Invalid win compound notation: " + string.Join("; ", result.Errors), nameof(notation));

        return new WinCondition { TargetCompound = result.Compound };
    }
}
