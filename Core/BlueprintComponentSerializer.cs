// File: BlueprintComponentSerializer.cs
// Purpose: Captures and restores the user configuration of components in blueprints.
// Part of: Elemental Synthesis - Game Specification

using System;
using System.Collections.Generic;
using System.Linq;

namespace ElementalSynthesis.Core;

/// <summary>
/// Converts component templates to and from the configuration data stored in a
/// blueprint file. Only user configuration and upgrades are kept: runtime
/// state, buffers, stored contents and the lock flag are never saved.
/// </summary>
internal static class BlueprintComponentSerializer
{
    /// <summary>
    /// The saved configuration of one blueprint component.
    /// </summary>
    internal sealed class ComponentData
    {
        public string TypeId { get; set; } = string.Empty;
        public int OffsetX { get; set; }
        public int OffsetY { get; set; }
        public int Rotation { get; set; }
        public int Tier { get; set; }
        public int MaxConnectors { get; set; }
        public PortData Inputs { get; set; } = new();
        public PortData Outputs { get; set; } = new();

        // Electron Emitter.
        public int UpgradeLevel { get; set; } = 1;

        // Core Stabilizer.
        public int ElementType { get; set; } = 1;
        public int OutputSide { get; set; }

        // Timed components.
        public int TimeReductionLevel { get; set; }

        // Filters.
        public string Mode { get; set; } = "any";
        public int Value { get; set; }
        public string Skeleton { get; set; } = string.Empty;
        public string TopMode { get; set; } = "any";
        public string RightMode { get; set; } = "any";
        public string BottomMode { get; set; } = "any";
        public string LeftMode { get; set; } = "any";
        public int TopValue { get; set; }
        public int RightValue { get; set; }
        public int BottomValue { get; set; }
        public int LeftValue { get; set; }

        // Rotator.
        public string Direction { get; set; } = "clockwise";

        // Matter Container.
        public int Capacity { get; set; } = 50;
        public List<AlarmData> Alarms { get; set; } = new();
    }

    /// <summary>An untriggered alarm configuration stored in a blueprint.</summary>
    internal sealed class AlarmData
    {
        public int Condition { get; set; }
        public int Threshold { get; set; }
    }

    /// <summary>
    /// Per-side port counts.
    /// </summary>
    internal sealed class PortData
    {
        public int Top { get; set; }
        public int Right { get; set; }
        public int Bottom { get; set; }
        public int Left { get; set; }
    }

    /// <summary>
    /// Captures a component template and its offset.
    /// </summary>
    internal static ComponentData Capture(Component component, int offsetX, int offsetY)
    {
        ArgumentNullException.ThrowIfNull(component);

        var data = new ComponentData
        {
            TypeId = component.TypeId,
            OffsetX = offsetX,
            OffsetY = offsetY,
            Rotation = component.Rotation,
            Tier = component.Tier,
            MaxConnectors = component.MaxConnectors,
            Inputs = CapturePorts(component.Inputs),
            Outputs = CapturePorts(component.Outputs)
        };

        switch (component)
        {
            case CoreStabilizer stabilizer:
                data.ElementType = stabilizer.ElementType;
                data.OutputSide = (int)stabilizer.OutputSide;
                break;
            case ElectronEmitter emitter:
                data.UpgradeLevel = emitter.UpgradeLevel;
                break;
            case AtomAcceleratorComponent accelerator:
                data.TimeReductionLevel = accelerator.TimeReductionLevel;
                break;
            case AtomColliderComponent collider:
                data.TimeReductionLevel = collider.TimeReductionLevel;
                break;
            case ElectronFilterComponent filter:
                data.TimeReductionLevel = filter.TimeReductionLevel;
                data.TopMode = filter.TopMode;
                data.TopValue = filter.TopValue;
                data.RightMode = filter.RightMode;
                data.RightValue = filter.RightValue;
                data.BottomMode = filter.BottomMode;
                data.BottomValue = filter.BottomValue;
                data.LeftMode = filter.LeftMode;
                data.LeftValue = filter.LeftValue;
                break;
            case NucleusFilterComponent filter:
                data.TimeReductionLevel = filter.TimeReductionLevel;
                data.Mode = filter.Mode;
                data.Value = filter.Value;
                break;
            case CompoundFilterComponent filter:
                data.TimeReductionLevel = filter.TimeReductionLevel;
                switch (filter)
                {
                    case CompoundNumberFilter numberFilter:
                        data.Mode = numberFilter.Mode;
                        data.Value = numberFilter.Value;
                        break;
                    case CompoundLengthFilter lengthFilter:
                        data.Mode = lengthFilter.Mode;
                        data.Value = lengthFilter.Value;
                        break;
                    case CompoundBoundFilter boundFilter:
                        data.Mode = boundFilter.Mode;
                        data.Value = boundFilter.Value;
                        break;
                    case CompoundShapeFilter shapeFilter:
                        data.Mode = shapeFilter.MatchMode;
                        data.Skeleton = shapeFilter.EncodeSkeleton();
                        break;
                }
                break;
            case LinkEnhancer enhancer:
                data.TimeReductionLevel = enhancer.TimeReductionLevel;
                break;
            case CompoundEnricher enricher:
                data.TimeReductionLevel = enricher.TimeReductionLevel;
                break;
            case RotatorComponent rotator:
                data.Direction = rotator.Direction;
                break;
            case MatterContainer container:
                data.Capacity = container.Capacity;
                data.Alarms = container.Alarms.Select(alarm => new AlarmData
                {
                    Condition = (int)alarm.Condition,
                    Threshold = alarm.Threshold
                }).ToList();
                break;
        }

        return data;
    }

    /// <summary>
    /// Recreates a clean, configured component from saved data.
    /// </summary>
    internal static Component Restore(ComponentData data)
    {
        ArgumentNullException.ThrowIfNull(data);

        var entry = ComponentCatalog.Find(data.TypeId)
            ?? throw new ArgumentException($"Unknown component type: {data.TypeId}", nameof(data));
        if (data.Rotation is not (0 or 90 or 180 or 270))
            throw new ArgumentException("Component rotation must be 0, 90, 180 or 270 degrees.", nameof(data));
        if (entry.TypeId == "CS" && !Enum.IsDefined(typeof(PortSide), data.OutputSide))
            throw new ArgumentException("Core Stabilizer output side is invalid.", nameof(data));

        var component = ComponentFactory.Create(entry, (0, 0), data.Rotation);
        component.Tier = data.Tier;

        switch (component)
        {
            case CoreStabilizer stabilizer:
                stabilizer.ElementType = Math.Clamp(data.ElementType, 1, 99);
                stabilizer.SetOutputSide((PortSide)Math.Clamp(data.OutputSide, 0, 3));
                break;
            case ElectronEmitter emitter:
                emitter.SetUpgradeLevel(data.UpgradeLevel);
                break;
            case AtomAcceleratorComponent accelerator:
                accelerator.TimeReductionLevel = data.TimeReductionLevel;
                break;
            case AtomColliderComponent collider:
                collider.TimeReductionLevel = data.TimeReductionLevel;
                break;
            case ElectronFilterComponent filter:
                filter.TimeReductionLevel = data.TimeReductionLevel;
                filter.TopMode = data.TopMode;
                filter.TopValue = data.TopValue;
                filter.RightMode = data.RightMode;
                filter.RightValue = data.RightValue;
                filter.BottomMode = data.BottomMode;
                filter.BottomValue = data.BottomValue;
                filter.LeftMode = data.LeftMode;
                filter.LeftValue = data.LeftValue;
                break;
            case NucleusFilterComponent filter:
                filter.TimeReductionLevel = data.TimeReductionLevel;
                filter.Mode = data.Mode;
                filter.Value = data.Value;
                break;
            case CompoundFilterComponent filter:
                filter.TimeReductionLevel = data.TimeReductionLevel;
                switch (filter)
                {
                    case CompoundNumberFilter numberFilter:
                        numberFilter.Mode = data.Mode;
                        numberFilter.Value = data.Value;
                        break;
                    case CompoundLengthFilter lengthFilter:
                        lengthFilter.Mode = data.Mode;
                        lengthFilter.Value = data.Value;
                        break;
                    case CompoundBoundFilter boundFilter:
                        boundFilter.Mode = data.Mode;
                        boundFilter.Value = data.Value;
                        break;
                    case CompoundShapeFilter shapeFilter:
                        shapeFilter.MatchMode = data.Mode;
                        shapeFilter.SetLinks(CompoundShapeFilter.DecodeSkeleton(data.Skeleton));
                        break;
                }
                break;
            case LinkEnhancer enhancer:
                enhancer.TimeReductionLevel = data.TimeReductionLevel;
                break;
            case CompoundEnricher enricher:
                enricher.TimeReductionLevel = data.TimeReductionLevel;
                break;
            case RotatorComponent rotator:
                rotator.Direction = string.IsNullOrWhiteSpace(data.Direction) ? "clockwise" : data.Direction;
                break;
            case MatterContainer container:
                if (data.Capacity > 0) container.SetCapacity(data.Capacity);
                foreach (var alarm in data.Alarms ?? new List<AlarmData>())
                {
                    container.AddAlarm(new ContainerAlarm(
                        (ContainerAlarmCondition)alarm.Condition, alarm.Threshold));
                }
                break;
        }

        // Persisted metadata is checked against the canonical component rather
        // than trusted to inject ports or bypass connector limits.
        if (component.MaxConnectors != data.MaxConnectors
            || !SamePorts(data.Inputs, component.Inputs)
            || !SamePorts(data.Outputs, component.Outputs))
        {
            throw new ArgumentException(
                $"Saved port layout or connector limit does not match {component.TypeId}.", nameof(data));
        }

        return component;
    }

    private static bool SamePorts(PortData saved, (int Top, int Right, int Bottom, int Left) canonical) =>
        saved.Top == canonical.Top && saved.Right == canonical.Right
        && saved.Bottom == canonical.Bottom && saved.Left == canonical.Left;

    private static PortData CapturePorts((int Top, int Right, int Bottom, int Left) ports) => new()
    {
        Top = ports.Top,
        Right = ports.Right,
        Bottom = ports.Bottom,
        Left = ports.Left
    };
}
