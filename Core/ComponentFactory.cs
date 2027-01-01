// File: ComponentFactory.cs
// Purpose: Creates runtime components with their production behavior and catalog ports.
// Part of: Elemental Synthesis - Game Specification

using System;

namespace ElementalSynthesis.Core;

/// <summary>
/// Creates the correct runtime component type for a catalog entry.
/// </summary>
public static class ComponentFactory
{
    /// <summary>
    /// Creates a component at a grid position.
    /// </summary>
    /// <param name="entry">The catalog entry describing the component.</param>
    /// <param name="position">The grid position.</param>
    /// <param name="rotation">The component rotation.</param>
    /// <returns>A production-capable subtype where available, otherwise a base component.</returns>
    public static Component Create(ComponentCatalogEntry entry, (int X, int Y) position, int rotation = 0)
    {
        ArgumentNullException.ThrowIfNull(entry);
        return entry.TypeId switch
        {
            "EE" => new ElectronEmitter(position, rotation),
            "CS" => new CoreStabilizer(position, rotation),
            "AP" => new AtomProducer(position, rotation),
            "AA" => new AtomAcceleratorComponent(position, rotation),
            "AC" => new AtomColliderComponent(position, rotation),
            "EF" => new ElectronFilterComponent(position, rotation),
            "NF" => new NucleusFilterComponent(position, rotation),
            "CNF" => new CompoundNumberFilter(position, rotation),
            "CLF" => new CompoundLengthFilter(position, rotation),
            "CCF" => new CompoundCyclicFilter(position, rotation),
            "CBF" => new CompoundBoundFilter(position, rotation),
            "CSF" => new CompoundShapeFilter(position, rotation),
            "IF" => new CompoundInertFilter(position, rotation),
            "EH" => new EnhancerComponent(position, rotation),
            "LE" => new LinkEnhancer(position, rotation),
            "CE" => new CompoundEnricher(position, rotation),
            "CH" => new CompoundEnhancer(position, rotation),
            "FZ" => new AtomicFuser(position, rotation),
            "CF" => new CompoundFuser(position, rotation),
            "ROT" => new RotatorComponent(position, rotation),
            "MIR" => new MirrorComponent(position, rotation),
            "REV" => new ReverserComponent(position, rotation),
            "PM" => new PatternMatch(position, rotation),
            "CON" => new MatterContainer(position, rotation),
            "SPL" => new SplitterComponent(position, rotation),
            "CSP" => new CompoundSplitter(position, rotation),
            _ => new Component(entry.TypeId, 1, position, rotation,
                (entry.Inputs.Top ? 1 : 0, entry.Inputs.Right ? 1 : 0,
                    entry.Inputs.Bottom ? 1 : 0, entry.Inputs.Left ? 1 : 0),
                (entry.Outputs.Top ? 1 : 0, entry.Outputs.Right ? 1 : 0,
                    entry.Outputs.Bottom ? 1 : 0, entry.Outputs.Left ? 1 : 0),
                entry.MaxConnectors)
        };
    }
}
