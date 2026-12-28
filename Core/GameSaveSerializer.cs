// File: GameSaveSerializer.cs
// Purpose: Converts game save data to/from JSON and components to/from saved state.
// Part of: Elemental Synthesis - Game Specification

using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace ElementalSynthesis.Core;

/// <summary>
/// Serializes a <see cref="GameSaveData"/> snapshot and converts individual
/// components, matter and connectors to and from their saved form.
/// </summary>
public static class GameSaveSerializer
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        PropertyNameCaseInsensitive = true,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull
    };

    /// <summary>Serializes a snapshot to JSON.</summary>
    public static string Serialize(GameSaveData data)
    {
        ArgumentNullException.ThrowIfNull(data);
        return JsonSerializer.Serialize(data, JsonOptions);
    }

    /// <summary>Deserializes a snapshot from JSON, or null when the text is invalid.</summary>
    public static GameSaveData? Deserialize(string json)
    {
        if (string.IsNullOrWhiteSpace(json)) return null;
        return JsonSerializer.Deserialize<GameSaveData>(json, JsonOptions);
    }

    /// <summary>Captures a placed component, its configuration and its stored contents.</summary>
    public static GameSaveData.ComponentData CaptureComponent(Component component)
    {
        ArgumentNullException.ThrowIfNull(component);

        var config = BlueprintComponentSerializer.Capture(component, 0, 0);
        var data = new GameSaveData.ComponentData
        {
            TypeId = component.TypeId,
            X = component.Position.X,
            Y = component.Position.Y,
            Rotation = component.Rotation,
            Tier = component.Tier,
            MaxConnectors = component.MaxConnectors,
            Inputs = CapturePorts(component.Inputs),
            Outputs = CapturePorts(component.Outputs),
            IsLocked = component.IsLocked,
            PurchasePrice = component.PurchasePrice,

            UpgradeLevel = config.UpgradeLevel,
            ElementType = config.ElementType,
            OutputSide = config.OutputSide,
            TimeReductionLevel = config.TimeReductionLevel,
            Mode = config.Mode,
            Value = config.Value,
            Skeleton = config.Skeleton,
            TopMode = config.TopMode,
            RightMode = config.RightMode,
            BottomMode = config.BottomMode,
            LeftMode = config.LeftMode,
            TopValue = config.TopValue,
            RightValue = config.RightValue,
            BottomValue = config.BottomValue,
            LeftValue = config.LeftValue,
            Direction = config.Direction
        };

        if (component is MatterContainer container)
        {
            data.Capacity = container.Capacity;
            data.Items = container.Items.Select(CaptureMatter).ToList();
            data.Alarms = container.Alarms.Select(alarm => new GameSaveData.ContainerAlarmData
            {
                Id = alarm.Id,
                Condition = (int)alarm.Condition,
                Threshold = alarm.Threshold,
                IsTriggered = alarm.IsTriggered
            }).ToList();
        }

        return data;
    }

    /// <summary>
    /// Recreates a component from saved data, including stored container contents,
    /// after validating its canonical port layout and connector limit.
    /// </summary>
    /// <exception cref="ArgumentException">The saved component metadata is invalid.</exception>
    public static Component RestoreComponent(GameSaveData.ComponentData data)
    {
        ArgumentNullException.ThrowIfNull(data);
        ArgumentNullException.ThrowIfNull(data.Inputs);
        ArgumentNullException.ThrowIfNull(data.Outputs);
        var position = (data.X, data.Y);

        var config = new BlueprintComponentSerializer.ComponentData
        {
            TypeId = data.TypeId,
            Rotation = data.Rotation,
            Tier = data.Tier,
            MaxConnectors = data.MaxConnectors,
            Inputs = RestorePorts(data.Inputs),
            Outputs = RestorePorts(data.Outputs),
            UpgradeLevel = data.UpgradeLevel,
            ElementType = data.ElementType,
            OutputSide = data.OutputSide,
            TimeReductionLevel = data.TimeReductionLevel,
            Mode = data.Mode,
            Value = data.Value,
            Skeleton = data.Skeleton,
            TopMode = data.TopMode,
            RightMode = data.RightMode,
            BottomMode = data.BottomMode,
            LeftMode = data.LeftMode,
            TopValue = data.TopValue,
            RightValue = data.RightValue,
            BottomValue = data.BottomValue,
            LeftValue = data.LeftValue,
            Direction = data.Direction
        };

        var component = BlueprintComponentSerializer.Restore(config);
        component.Position = position;

        component.IsLocked = data.IsLocked;
        component.PurchasePrice = ComponentCostCalculator.NormalizePrice(data.PurchasePrice);

        if (component is MatterContainer container)
        {
            if (data.Capacity > 0) container.SetCapacity(data.Capacity);
            foreach (var item in data.Items) container.TryAdd(RestoreMatter(item));
            container.RestoreAlarms((data.Alarms ?? new List<GameSaveData.ContainerAlarmData>())
                .Select(saved =>
                {
                    var alarm = new ContainerAlarm(
                        (ContainerAlarmCondition)saved.Condition, saved.Threshold, saved.Id);
                    alarm.RestoreTriggered(saved.IsTriggered);
                    return alarm;
                }));
        }

        return component;
    }

    /// <summary>Captures a stored atom or compound.</summary>
    public static GameSaveData.MatterData CaptureMatter(Compound matter)
    {
        ArgumentNullException.ThrowIfNull(matter);

        return new GameSaveData.MatterData
        {
            Notation = matter.Notation,
            Atoms = matter.Atoms.Select(positioned => new GameSaveData.AtomData
            {
                X = positioned.X,
                Y = positioned.Y,
                NucleusNumber = positioned.Atom.NucleusNumber,
                Top = positioned.Atom.Top,
                Right = positioned.Atom.Right,
                Bottom = positioned.Atom.Bottom,
                Left = positioned.Atom.Left
            }).ToList(),
            Bonds = matter.Bonds.Select(bond => new GameSaveData.BondData
            {
                FromX = bond.From.X,
                FromY = bond.From.Y,
                ToX = bond.To.X,
                ToY = bond.To.Y,
                Strength = bond.Strength
            }).ToList()
        };
    }

    /// <summary>Recreates a stored atom or compound.</summary>
    public static Compound RestoreMatter(GameSaveData.MatterData data)
    {
        ArgumentNullException.ThrowIfNull(data);

        var matter = new Compound(data.Notation);
        foreach (var saved in data.Atoms)
        {
            matter.Atoms.Add(new PositionedAtom(
                new Atom(saved.Top, saved.Right, saved.Bottom, saved.Left, saved.NucleusNumber),
                saved.X, saved.Y));
        }

        foreach (var bond in data.Bonds)
        {
            matter.Bonds.Add(new CompoundBond(
                (bond.FromX, bond.FromY), (bond.ToX, bond.ToY), bond.Strength));
        }

        matter.Normalize();
        return matter;
    }

    /// <summary>Captures a connector and its routed cells.</summary>
    public static GameSaveData.ConnectorData CaptureConnector(Connector connector)
    {
        ArgumentNullException.ThrowIfNull(connector);

        return new GameSaveData.ConnectorData
        {
            FromX = connector.From.X,
            FromY = connector.From.Y,
            FromSide = (int)connector.FromSide,
            ToX = connector.To.X,
            ToY = connector.To.Y,
            ToSide = (int)connector.ToSide,
            OutputIndex = connector.OutputIndex,
            Cells = connector.Cells.Select(cell => new GameSaveData.CellData { X = cell.X, Y = cell.Y }).ToList()
        };
    }

    /// <summary>Recreates a connector from saved data after validating both port sides.</summary>
    /// <exception cref="ArgumentException">A saved port side is invalid.</exception>
    public static Connector RestoreConnector(GameSaveData.ConnectorData data)
    {
        ArgumentNullException.ThrowIfNull(data);
        ArgumentNullException.ThrowIfNull(data.Cells);
        if (!Enum.IsDefined(typeof(PortSide), data.FromSide)
            || !Enum.IsDefined(typeof(PortSide), data.ToSide))
        {
            throw new ArgumentException("Connector endpoints must use valid port sides.", nameof(data));
        }

        return new Connector(
            (data.FromX, data.FromY),
            (PortSide)data.FromSide,
            (data.ToX, data.ToY),
            (PortSide)data.ToSide,
            data.Cells.Select(cell => (cell.X, cell.Y)).ToArray(),
            data.OutputIndex);
    }

    /// <summary>Captures a tech node's mutable state.</summary>
    public static GameSaveData.TechNodeData CaptureTechNode(TechNode node)
    {
        ArgumentNullException.ThrowIfNull(node);

        return new GameSaveData.TechNodeData
        {
            Id = node.Id,
            IsUnlocked = node.IsUnlocked,
            IsPurchased = node.IsPurchased,
            CurrentLevel = node.CurrentLevel
        };
    }

    private static GameSaveData.PortData CapturePorts((int Top, int Right, int Bottom, int Left) ports) => new()
    {
        Top = ports.Top,
        Right = ports.Right,
        Bottom = ports.Bottom,
        Left = ports.Left
    };

    private static BlueprintComponentSerializer.PortData RestorePorts(GameSaveData.PortData ports) => new()
    {
        Top = ports.Top,
        Right = ports.Right,
        Bottom = ports.Bottom,
        Left = ports.Left
    };
}
