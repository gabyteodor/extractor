// File: CoreStabilizer.cs
// Purpose: CS (Core Stabilizer) production component.
// Produces element X per second, 2 outputs.
// Part of: Elemental Synthesis - Game Specification

namespace ElementalSynthesis.Core;

/// <summary>
/// Represents a Core Stabilizer component.
/// Produces element X per second with 2 outputs.
/// </summary>
public class CoreStabilizer : Component
{
    /// <summary>
    /// The element type produced by this stabilizer.
    /// </summary>
    public int ElementType { get; set; } = 1;

    /// <summary>
    /// The rate of element production per second.
    /// </summary>
    public double ProductionRate { get; set; } = 1.0;

    /// <summary>
    /// Creates a new CoreStabilizer component.
    /// </summary>
    /// <param name="position">The grid position.</param>
    /// <param name="rotation">The rotation in degrees.</param>
    public CoreStabilizer((int X, int Y) position, int rotation = 0)
        : base("CS", 2, position, rotation,
            inputs: (0, 0, 0, 0), // No inputs
            outputs: (1, 0, 1, 0), // 2 outputs (alternating)
            maxConnectors: 2)
    {
        TypeId = "CS";
        Tier = 2;
        ElementType = 1;
        State = ComponentState.Idle;
    }

    /// <summary>
    /// Updates the component state (called per game tick).
    /// </summary>
    /// <param name="elapsedSeconds">Time elapsed since last update.</param>
    public void Update(double elapsedSeconds)
    {
        State = ComponentState.Processing;
        // Production logic would be handled by the game tick loop
    }

    public override string ToString()
    {
        return $"CoreStabilizer(Element={ElementType}, Rate={ProductionRate}/s, Outputs={Outputs.Top},{Outputs.Right},{Outputs.Bottom},{Outputs.Left})";
    }
}