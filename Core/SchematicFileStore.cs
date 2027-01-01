// File: SchematicFileStore.cs
// Purpose: JSON persistence for the server-wide Schematix market.
// Spec: Section 10.4 - Market persistence
// Part of: Elemental Synthesis - Game Specification

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;

namespace ElementalSynthesis.Core;

/// <summary>
/// Reads and writes the shared schematic market, including seller earnings
/// that have not yet been credited to an online session.
/// </summary>
public static class SchematicFileStore
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        PropertyNameCaseInsensitive = true
    };

    /// <summary>
    /// Loads every valid listing and pending seller earning from a file.
    /// A missing or unreadable file yields an empty market; malformed listings
    /// are skipped individually.
    /// </summary>
    /// <param name="path">The JSON file path.</param>
    /// <param name="pendingEarnings">Pending earnings by seller identity.</param>
    /// <returns>The loaded listed schematics, in file order.</returns>
    public static IReadOnlyList<Schematic> Load(
        string path,
        out IReadOnlyDictionary<string, double> pendingEarnings)
    {
        pendingEarnings = new Dictionary<string, double>(StringComparer.Ordinal);
        if (string.IsNullOrWhiteSpace(path) || !File.Exists(path))
            return Array.Empty<Schematic>();

        try
        {
            var file = JsonSerializer.Deserialize<SchematicMarketFileData>(
                File.ReadAllText(path), JsonOptions);
            if (file is null) return Array.Empty<Schematic>();

            var schematics = new List<Schematic>();
            foreach (var saved in file.Schematics ?? new List<SchematicData>())
            {
                try
                {
                    var schematic = SchematicSerializer.Restore(saved);
                    if (schematic.IsListed) schematics.Add(schematic);
                }
                catch (Exception exception) when (exception is ArgumentException or InvalidOperationException)
                {
                    Console.WriteLine($"Schematic '{saved.Name}' skipped: {exception.Message}");
                }
            }

            var earnings = new Dictionary<string, double>(StringComparer.Ordinal);
            foreach (var entry in file.PendingEarnings ?? new Dictionary<string, double>())
            {
                if (string.IsNullOrWhiteSpace(entry.Key)) continue;
                if (!double.IsFinite(entry.Value) || entry.Value <= 0) continue;
                earnings[entry.Key] = entry.Value;
            }

            pendingEarnings = earnings;
            return schematics;
        }
        catch (Exception exception)
        {
            Console.WriteLine($"Schematic market load error: {exception.Message}");
            return Array.Empty<Schematic>();
        }
    }

    /// <summary>
    /// Writes all listings and pending earnings, creating the parent directory
    /// when needed.
    /// </summary>
    /// <param name="schematics">The listed schematics.</param>
    /// <param name="pendingEarnings">Pending earnings by seller identity.</param>
    /// <param name="path">The JSON file path.</param>
    /// <returns>true when the file was written.</returns>
    public static bool Save(
        IEnumerable<Schematic> schematics,
        IReadOnlyDictionary<string, double> pendingEarnings,
        string path)
    {
        ArgumentNullException.ThrowIfNull(schematics);
        ArgumentNullException.ThrowIfNull(pendingEarnings);
        if (string.IsNullOrWhiteSpace(path)) return false;

        try
        {
            var file = new SchematicMarketFileData
            {
                Schematics = schematics.Select(SchematicSerializer.Capture).ToList(),
                PendingEarnings = pendingEarnings
                    .Where(entry => entry.Value > 0 && double.IsFinite(entry.Value))
                    .ToDictionary(entry => entry.Key, entry => entry.Value, StringComparer.Ordinal)
            };

            var directory = Path.GetDirectoryName(Path.GetFullPath(path));
            if (!string.IsNullOrEmpty(directory)) Directory.CreateDirectory(directory);

            File.WriteAllText(path, JsonSerializer.Serialize(file, JsonOptions));
            return true;
        }
        catch (Exception exception)
        {
            Console.WriteLine($"Schematic market save error: {exception.Message}");
            return false;
        }
    }

    private sealed class SchematicMarketFileData
    {
        public int Version { get; set; } = 1;
        public List<SchematicData> Schematics { get; set; } = new();
        public Dictionary<string, double> PendingEarnings { get; set; } = new(StringComparer.Ordinal);
    }
}
