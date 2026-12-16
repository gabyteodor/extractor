// File: ElectronEmitter.cs
// Purpose: EE (Electron Emitter) production component.
// Produces electrons per second, 4 outputs.
// Part of: Elemental Synthesis - Game Specification

namespace ElementalSynthesis.Core;

/// <summary>
/// Represents an Electron Emitter component.
/// Produces electrons per second across 4 output areas.
/// </summary>
public class ElectronEmitter : Component
{
    /// <summary>
    /// The rate of electron production per second.
    /// </summary>
    public double ProductionRate { get; set; } = 1.0;

    /// <summary>
    /// Creates a new ElectronEmitter component.
    /// </summary>
    /// <param name="position">The grid position.</param>
    /// <param name="rotation">The rotation in degrees.</param>
    public ElectronEmitter((int X, int Y) position, int rotation = 0)
        : base("EE", 1, position, rotation,
            inputs: (0, 0, 0, 0), // No inputs
            outputs: (1, 1, 1, 1), // 1 electron per second per output area
            maxConnectors: 4)
    {
        TypeId = "EE";
        Tier = 1;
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
        return $"ElectronEmitter(Rate={ProductionRate}/s, Outputs={Outputs.Top},{Outputs.Right},{Outputs.Bottom},{Outputs.Left})";
    }
}