// File: ComponentCloner.cs
// Purpose: Creates fresh component copies that keep configuration but drop runtime state and contents.
// Part of: Elemental Synthesis - Game Specification

using System;
using System.Linq;

namespace ElementalSynthesis.Core;

/// <summary>
/// Creates fresh copies of placed components. User configuration (element and
/// output side, filter conditions, rotator direction, upgrade levels) is copied;
/// runtime state, buffers, locks and stored contents are not.
/// </summary>
public static class ComponentCloner
{
    /// <summary>
    /// Creates a new component of the same type and rotation at a grid position.
    /// The copy starts idle, unlocked and empty.
    /// </summary>
    /// <param name="source">The component whose configuration is copied.</param>
    /// <param name="position">The grid position of the new component.</param>
    /// <returns>A fresh component instance.</returns>
    public static Component CreateFreshCopy(Component source, (int X, int Y) position)
    {
        ArgumentNullException.ThrowIfNull(source);

        var entry = ComponentCatalog.Find(source.TypeId)
            ?? throw new ArgumentException($"Unknown component type: {source.TypeId}", nameof(source));

        var copy = ComponentFactory.Create(entry, position, source.Rotation);
        copy.Tier = source.Tier;
        copy.MaxConnectors = source.MaxConnectors;

        switch (source)
        {
            case CoreStabilizer stabilizer when copy is CoreStabilizer target:
                target.ElementType = stabilizer.ElementType;
                target.SetOutputSide(stabilizer.OutputSide);
                break;
            case ElectronEmitter emitter when copy is ElectronEmitter target:
                target.SetUpgradeLevel(emitter.UpgradeLevel);
                break;
            case AtomAcceleratorComponent accelerator when copy is AtomAcceleratorComponent target:
                target.TimeReductionLevel = accelerator.TimeReductionLevel;
                break;
            case AtomColliderComponent collider when copy is AtomColliderComponent colliderTarget:
                colliderTarget.TimeReductionLevel = collider.TimeReductionLevel;
                break;
            case ElectronFilterComponent filter when copy is ElectronFilterComponent target:
                target.TimeReductionLevel = filter.TimeReductionLevel;
                target.TopMode = filter.TopMode;
                target.TopValue = filter.TopValue;
                target.RightMode = filter.RightMode;
                target.RightValue = filter.RightValue;
                target.BottomMode = filter.BottomMode;
                target.BottomValue = filter.BottomValue;
                target.LeftMode = filter.LeftMode;
                target.LeftValue = filter.LeftValue;
                break;
            case NucleusFilterComponent filter when copy is NucleusFilterComponent target:
                target.TimeReductionLevel = filter.TimeReductionLevel;
                target.Mode = filter.Mode;
                target.Value = filter.Value;
                break;
            case CompoundFilterComponent filter when copy is CompoundFilterComponent target:
                target.TimeReductionLevel = filter.TimeReductionLevel;
                switch (filter)
                {
                    case CompoundNumberFilter numberFilter when target is CompoundNumberFilter numberTarget:
                        numberTarget.Mode = numberFilter.Mode;
                        numberTarget.Value = numberFilter.Value;
                        break;
                    case CompoundLengthFilter lengthFilter when target is CompoundLengthFilter lengthTarget:
                        lengthTarget.Mode = lengthFilter.Mode;
                        lengthTarget.Value = lengthFilter.Value;
                        break;
                    case CompoundBoundFilter boundFilter when target is CompoundBoundFilter boundTarget:
                        boundTarget.Mode = boundFilter.Mode;
                        boundTarget.Value = boundFilter.Value;
                        break;
                    case CompoundShapeFilter shapeFilter when target is CompoundShapeFilter shapeTarget:
                        shapeTarget.MatchMode = shapeFilter.MatchMode;
                        shapeTarget.SetLinks(shapeFilter.Links.Select(link =>
                            new ShapeLink(link.From, link.To, link.Strength)));
                        break;
                }
                break;
            case LinkEnhancer enhancer when copy is LinkEnhancer enhancerTarget:
                enhancerTarget.TimeReductionLevel = enhancer.TimeReductionLevel;
                break;
            case CompoundEnricher enricher when copy is CompoundEnricher enricherTarget:
                enricherTarget.TimeReductionLevel = enricher.TimeReductionLevel;
                enricherTarget.SuccessChanceLevel = enricher.SuccessChanceLevel;
                break;
            case MatterContainer container when copy is MatterContainer target:
                foreach (var alarm in container.Alarms) target.AddAlarm(alarm.CreateFreshCopy());
                break;
            case RotatorComponent rotator when copy is RotatorComponent target:
                target.Direction = rotator.Direction;
                break;
        }

        // Preserve the exact port layout; rotation may have remapped the sides.
        // A Core Stabilizer derives its port from the configured output side.
        if (source is not CoreStabilizer)
        {
            copy.Inputs = source.Inputs;
            copy.Outputs = source.Outputs;
        }

        return copy;
    }
}
