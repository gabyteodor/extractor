// File: ElectronEmitter.cs
// Purpose: EE (Electron Emitter) component. Supplies an electron charge cap to
//          connected Atom Producers based on its upgrade level.
// Part of: Elemental Synthesis - Game Specification

using System;

namespace ElementalSynthesis.Core;

/// <summary>
/// Supplies an electron charge cap to connected Atom Producers.
/// </summary>
public class ElectronEmitter : Component
{
    public const int MaximumUpgradeLevel = 16;
    private double _productionRate = 1.0;

    /// <summary>
    /// Gets or sets the electron production rate per connected output per second.
    /// </summary>
    public double ProductionRate
    {
        get => _productionRate;
        set => _productionRate = double.IsFinite(value) && value >= 0
            ? value
            : throw new ArgumentOutOfRangeException(nameof(value));
    }

    /// <summary>
    /// Gets the emitter upgrade level.
    /// </summary>
    public int UpgradeLevel { get; private set; } = 1;

    /// <summary>
    /// Gets the maximum atom charge unlocked by this emitter.
    /// </summary>
    public int MaximumAtomCharge => UpgradeLevel;

    /// <summary>
    /// Creates an electron emitter.
    /// </summary>
    public ElectronEmitter((int X, int Y) position, int rotation = 0)
        : base("EE", 1, position, rotation,
            inputs: (0, 0, 0, 0), outputs: (1, 1, 1, 1), maxConnectors: 4)
    {
        State = ComponentState.Idle;
        ProductionRate = MaximumAtomCharge;
    }

    /// <summary>
    /// Upgrades the emitter, increasing its charge cap by one.
    /// </summary>
    /// <returns>true when upgraded; false at maximum level.</returns>
    public bool Upgrade()
    {
        if (UpgradeLevel >= MaximumUpgradeLevel) return false;
        UpgradeLevel++;
        ProductionRate = MaximumAtomCharge;
        return true;
    }

    /// <summary>
    /// Restores a previously upgraded level when cloning an emitter.
    /// </summary>
    /// <param name="level">The upgrade level to restore (clamped to the valid range).</param>
    internal void SetUpgradeLevel(int level)
    {
        UpgradeLevel = Math.Clamp(level, 1, MaximumUpgradeLevel);
        ProductionRate = MaximumAtomCharge;
    }

    /// <summary>
    /// Marks the emitter active for compatibility with manual component updates.
    /// </summary>
    public void Update(double elapsedSeconds) => State = ComponentState.Processing;

    public override string ToString() =>
        $"ElectronEmitter(Level={UpgradeLevel}, Rate={ProductionRate}/s)";
}
