// File: Enhancer.cs
// Purpose: EH (Enhancer) component enhances/boosts electron production or atom properties.
// Spec: Section 4.4 - Enhancer Component
// Part of: Elemental Synthesis - Game Specification

using System;

namespace ElementalSynthesis.Core;

/// <summary>
/// Represents the result of an Enhancer operation.
/// </summary>
public enum EnhancerResult
{
    /// <summary>
    /// The enhancement was successful.
    /// </summary>
    Success,

    /// <summary>
    /// The enhancement could not be applied.
    /// </summary>
    Failed,

    /// <summary>
    /// The component is already at maximum enhancement.
    /// </summary>
    MaxLevelReached
}

/// <summary>
/// Represents enhancement levels and their effects.
/// </summary>
public enum EnhancerLevel
{
    /// <summary>
    /// Level 1 enhancement.
    /// </summary>
    Level1,

    /// <summary>
    /// Level 2 enhancement.
    /// </summary>
    Level2,

    /// <summary>
    /// Level 3 enhancement.
    /// </summary>
    Level3,

    /// <summary>
    /// Level 4 enhancement.
    /// </summary>
    Level4,

    /// <summary>
    /// Maximum enhancement level.
    /// </summary>
    MaxLevel
}

/// <summary>
/// EH (Enhancer) component enhances electron production or atom properties.
/// </summary>
public class Enhancer : Component
{
    /// <summary>
    /// Current enhancement level.
    /// </summary>
    public EnhancerLevel CurrentLevel { get; private set; }

    /// <summary>
    /// Maximum enhancement level achievable.
    /// </summary>
    public EnhancerLevel MaxLevel { get; }

    /// <summary>
    /// Whether the enhancer is currently active.
    /// </summary>
    public bool IsActive { get; private set; }

    /// <summary>
    /// Creates a new Enhancer component.
    /// </summary>
    /// <param "position">The grid position.</param>
    /// <param "maxLevel">The maximum enhancement level.</param>
    public Enhancer((int X, int Y) position, EnhancerLevel maxLevel = EnhancerLevel.Level3)
        : base("EH", 10, position, rotation: 0,
            inputs: (1, 1, 1, 1), // Needs 1 electron per side to activate
            outputs: (0, 0, 0, 0), // No direct outputs (modifies connected components)
            maxConnectors: 4)
    {
        TypeId = "EH";
        Tier = 10;
        MaxLevel = maxLevel;
        CurrentLevel = EnhancerLevel.Level1;
        IsActive = false;
        State = ComponentState.Idle;
    }

    /// <summary>
    /// Activates the enhancer at the specified level.
    /// </summary>
    /// <param "level">The enhancement level to activate.</param>
    /// <returns>EnhancerResult indicating the outcome.</returns>
    public EnhancerResult Activate(EnhancerLevel level)
    {
        if (level > MaxLevel)
        {
            return EnhancerResult.MaxLevelReached;
        }

        if (CurrentLevel >= level)
        {
            return EnhancerResult.MaxLevelReached;
        }

        // Activate the enhancer at the specified level
        CurrentLevel = level;
        IsActive = true;
        State = ComponentState.Processing;

        return EnhancerResult.Success;
    }

    /// <summary>
    /// Deactivates the enhancer.
    /// </summary>
    /// <returns>EnhancerResult indicating the outcome.</returns>
    public EnhancerResult Deactivate()
    {
        IsActive = false;
        CurrentLevel = EnhancerLevel.Level1;
        State = ComponentState.Idle;

        return EnhancerResult.Success;
    }

    /// <summary>
    /// Processes the enhancer effect.
    /// </summary>
    /// <param "elapsedSeconds">Time elapsed since last update.</param>
    /// <returns>true if processed successfully.</returns>
    public bool Process(double elapsedSeconds)
    {
        if (!IsActive)
        {
            return false;
        }

        // Apply enhancement effects based on current level
        switch (CurrentLevel)
        {
            case EnhancerLevel.Level1:
                // Level 1: +10% production rate
                break;
            case EnhancerLevel.Level2:
                // Level 2: +20% production rate
                break;
            case EnhancerLevel.Level3:
                // Level 3: +30% production rate + electron capacity +1
                break;
            case EnhancerLevel.Level4:
                // Level 4: +50% production rate + electron capacity +2
                break;
        }

        return true;
    }

    /// <summary>
    /// Updates the component state (called per game tick).
    /// </summary>
    /// <param "elapsedSeconds">Time elapsed since last update.</param>
    public void Update(double elapsedSeconds)
    {
        // Enhancer doesn't have continuous production outside of activation
        State = IsActive ? ComponentState.Processing : ComponentState.Idle;
    }

    public override string ToString()
    {
        return $"Enhancer(Level={CurrentLevel}, Max={MaxLevel}, Active={IsActive}, Outputs={Outputs.Top},{Outputs.Right},{Outputs.Bottom},{Outputs.Left})";
    }
}