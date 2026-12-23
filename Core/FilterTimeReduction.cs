// File: FilterTimeReduction.cs
// Purpose: Shared timing constants for tech-reduced filter processing.
// Part of: Elemental Synthesis - Game Specification

using System;

namespace ElementalSynthesis.Core;

/// <summary>
/// Time reduction shared by the timed filters (Electron, Nucleus and Compound)
/// and the Link Enhancer. Each tech level removes <see cref="SecondsPerLevel"/>
/// from the base 10s, and <see cref="MaximumLevel"/> levels leave a 1 second minimum.
/// </summary>
public static class FilterTimeReduction
{
    /// <summary>
    /// Seconds removed from a filter's processing time per tech level.
    /// </summary>
    public const double SecondsPerLevel = 0.03;

    /// <summary>
    /// The maximum tech reduction level for filters.
    /// </summary>
    public const int MaximumLevel = 300;

    /// <summary>
    /// Gets the effective processing time for a base duration at a reduction level.
    /// Levels outside 0..<see cref="MaximumLevel"/> are clamped and the result
    /// never drops below 0.01 seconds.
    /// </summary>
    /// <param name="baseSeconds">The unreduced processing time.</param>
    /// <param name="level">The tech reduction level.</param>
    /// <returns>The reduced processing time in seconds.</returns>
    public static double Apply(double baseSeconds, int level) =>
        Math.Max(0.01, baseSeconds - SecondsPerLevel * Math.Clamp(level, 0, MaximumLevel));
}
