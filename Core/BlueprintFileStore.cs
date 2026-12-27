// File: BlueprintFileStore.cs
// Purpose: JSON persistence for the saved blueprint library.
// Part of: Elemental Synthesis - Game Specification

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;

namespace ElementalSynthesis.Core;

/// <summary>
/// Reads and writes the blueprint library as JSON on the server file system.
/// </summary>
public static class BlueprintFileStore
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        PropertyNameCaseInsensitive = true
    };

    /// <summary>
    /// Loads every valid blueprint from a file. A missing or unreadable file
    /// yields an empty list; individual malformed blueprints are skipped.
    /// </summary>
    /// <param name="path">The JSON file path.</param>
    /// <returns>The loaded blueprints, in file order.</returns>
    public static IReadOnlyList<Blueprint> Load(string path)
    {
        if (string.IsNullOrWhiteSpace(path) || !File.Exists(path)) return Array.Empty<Blueprint>();

        try
        {
            var file = JsonSerializer.Deserialize<BlueprintFileData>(File.ReadAllText(path), JsonOptions);
            if (file?.Blueprints is null) return Array.Empty<Blueprint>();

            var blueprints = new List<Blueprint>();
            foreach (var saved in file.Blueprints)
            {
                if (string.IsNullOrWhiteSpace(saved.Name)) continue;
                try
                {
                    blueprints.Add(Restore(saved));
                }
                catch (Exception exception) when (exception is ArgumentException or InvalidOperationException)
                {
                    Console.WriteLine($"Blueprint '{saved.Name}' skipped: {exception.Message}");
                }
            }

            return blueprints;
        }
        catch (Exception exception)
        {
            Console.WriteLine($"Blueprint load error: {exception.Message}");
            return Array.Empty<Blueprint>();
        }
    }

    /// <summary>
    /// Writes every blueprint to a JSON file, creating the parent directory if needed.
    /// </summary>
    /// <param name="blueprints">The blueprints to write.</param>
    /// <param name="path">The JSON file path.</param>
    /// <returns>true when the file was written.</returns>
    public static bool Save(IEnumerable<Blueprint> blueprints, string path)
    {
        ArgumentNullException.ThrowIfNull(blueprints);
        if (string.IsNullOrWhiteSpace(path)) return false;

        try
        {
            var file = new BlueprintFileData
            {
                Blueprints = blueprints.Select(CreateSaveData).ToList()
            };

            var directory = Path.GetDirectoryName(Path.GetFullPath(path));
            if (!string.IsNullOrEmpty(directory)) Directory.CreateDirectory(directory);

            File.WriteAllText(path, JsonSerializer.Serialize(file, JsonOptions));
            return true;
        }
        catch (Exception exception)
        {
            Console.WriteLine($"Blueprint save error: {exception.Message}");
            return false;
        }
    }

    private static BlueprintData CreateSaveData(Blueprint blueprint) => new()
    {
        Name = blueprint.Name,
        SavedAt = blueprint.SavedAt,
        Components = blueprint.Components
            .Select(component => BlueprintComponentSerializer.Capture(
                component.Template, component.OffsetX, component.OffsetY))
            .ToList(),
        Connectors = blueprint.Connectors.Select(connector => new ConnectorData
        {
            FromOffsetX = connector.FromOffsetX,
            FromOffsetY = connector.FromOffsetY,
            FromSide = (int)connector.FromSide,
            ToOffsetX = connector.ToOffsetX,
            ToOffsetY = connector.ToOffsetY,
            ToSide = (int)connector.ToSide,
            OutputIndex = connector.OutputIndex,
            Cells = connector.Cells.Select(cell => new CellData { X = cell.X, Y = cell.Y }).ToList()
        }).ToList()
    };

    private static Blueprint Restore(BlueprintData data)
    {
        var components = data.Components
            .Select(component => new BlueprintComponent(
                BlueprintComponentSerializer.Restore(component), component.OffsetX, component.OffsetY))
            .ToArray();
        if (components.Select(component => (component.OffsetX, component.OffsetY)).Distinct().Count()
            != components.Length)
        {
            throw new InvalidOperationException("Blueprint component offsets must be unique.");
        }

        var grid = new ComponentGrid();
        foreach (var component in components)
        {
            var placed = ComponentCloner.CreateFreshCopy(
                component.Template, (component.OffsetX, component.OffsetY));
            if (!grid.TryPlace(placed))
                throw new InvalidOperationException("Blueprint components overlap.");
        }

        var connectors = data.Connectors.Select(connector => new Connector(
            (connector.FromOffsetX, connector.FromOffsetY), (PortSide)connector.FromSide,
            (connector.ToOffsetX, connector.ToOffsetY), (PortSide)connector.ToSide,
            connector.Cells.Select(cell => (cell.X, cell.Y)).ToArray(),
            connector.OutputIndex)).ToArray();
        if (!ConnectorNetworkValidator.TryValidate(grid, connectors, out var validated))
            throw new InvalidOperationException("Blueprint connector network is invalid.");

        var restoredConnectors = validated.Select(connector => new BlueprintConnector(
            connector.From.X, connector.From.Y, connector.FromSide,
            connector.To.X, connector.To.Y, connector.ToSide,
            connector.Cells, connector.OutputIndex)).ToArray();

        return new Blueprint(data.Name, components, restoredConnectors, data.SavedAt);
    }

    private sealed class BlueprintFileData
    {
        public List<BlueprintData> Blueprints { get; set; } = new();
    }

    private sealed class BlueprintData
    {
        public string Name { get; set; } = string.Empty;
        public DateTime SavedAt { get; set; }
        public List<BlueprintComponentSerializer.ComponentData> Components { get; set; } = new();
        public List<ConnectorData> Connectors { get; set; } = new();
    }

    private sealed class ConnectorData
    {
        public int FromOffsetX { get; set; }
        public int FromOffsetY { get; set; }
        public int FromSide { get; set; }
        public int ToOffsetX { get; set; }
        public int ToOffsetY { get; set; }
        public int ToSide { get; set; }
        public int OutputIndex { get; set; } = Connector.UnspecifiedOutputIndex;
        public List<CellData> Cells { get; set; } = new();
    }

    private sealed class CellData
    {
        public int X { get; set; }
        public int Y { get; set; }
    }
}
