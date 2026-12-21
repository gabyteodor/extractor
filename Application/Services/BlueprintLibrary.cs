// File: BlueprintLibrary.cs
// Purpose: Shared library of saved blueprints, persisted to the server file system.
// Part of: Elemental Synthesis - Game Specification

using System;
using System.Collections.Generic;
using System.Linq;
using ElementalSynthesis.Core;

namespace ElementalSynthesis.Application.Services;

/// <summary>
/// Holds the player's saved blueprints and keeps them persisted as JSON.
/// The web host registers one library per player; tests may use it directly.
/// </summary>
public sealed class BlueprintLibrary
{
    private readonly object _syncRoot = new();
    private readonly List<Blueprint> _blueprints = new();
    private readonly string? _filePath;

    /// <summary>
    /// Creates a blueprint library, loading any existing file.
    /// </summary>
    /// <param name="filePath">
    /// The JSON file used for persistence, or null to keep the library in memory.
    /// </param>
    public BlueprintLibrary(string? filePath = null)
    {
        _filePath = string.IsNullOrWhiteSpace(filePath) ? null : filePath;
        if (_filePath is not null)
        {
            foreach (var blueprint in BlueprintFileStore.Load(_filePath))
                _blueprints.Add(blueprint);
        }
    }

    /// <summary>
    /// Raised after a blueprint is added.
    /// </summary>
    public event EventHandler? Changed;

    /// <summary>
    /// A snapshot of the saved blueprints, oldest first.
    /// </summary>
    public IReadOnlyList<Blueprint> Blueprints
    {
        get
        {
            lock (_syncRoot) return _blueprints.ToArray();
        }
    }

    /// <summary>
    /// Finds a blueprint by name (case-insensitive), or null.
    /// </summary>
    public Blueprint? Find(string name)
    {
        if (string.IsNullOrWhiteSpace(name)) return null;
        lock (_syncRoot)
        {
            return _blueprints.FirstOrDefault(blueprint =>
                string.Equals(blueprint.Name, name.Trim(), StringComparison.OrdinalIgnoreCase));
        }
    }

    /// <summary>
    /// Adds a blueprint with a unique name and writes the library to disk.
    /// Nothing is kept when the name is taken or the file cannot be written.
    /// </summary>
    /// <param name="blueprint">The blueprint to save.</param>
    /// <param name="error">Why the blueprint was rejected, or null on success.</param>
    /// <returns>true when the blueprint was saved.</returns>
    public bool TrySave(Blueprint blueprint, out string? error)
    {
        ArgumentNullException.ThrowIfNull(blueprint);
        error = null;

        if (blueprint.Components.Count == 0)
        {
            error = "The blueprint has no components.";
            return false;
        }

        lock (_syncRoot)
        {
            if (_blueprints.Any(existing =>
                    string.Equals(existing.Name, blueprint.Name, StringComparison.OrdinalIgnoreCase)))
            {
                error = $"A blueprint named '{blueprint.Name}' already exists.";
                return false;
            }

            _blueprints.Add(blueprint);
            if (_filePath is not null && !BlueprintFileStore.Save(_blueprints, _filePath))
            {
                _blueprints.Remove(blueprint);
                error = "The blueprint could not be written to disk.";
                return false;
            }
        }

        Changed?.Invoke(this, EventArgs.Empty);
        return true;
    }
}
