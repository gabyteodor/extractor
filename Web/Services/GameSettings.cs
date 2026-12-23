// File: GameSettings.cs
// Purpose: Holds user-configurable display settings and persists them per player.
// Part of: Elemental Synthesis - Game Specification

using System.Text.Json;

namespace ElementalSynthesis.Web.Services;

/// <summary>
/// Mutable UI settings for one player. Registered per Blazor circuit so each
/// connected user has their own values; when a file path is configured the
/// settings are loaded at startup and written back on <see cref="Save"/>.
/// </summary>
public class GameSettings
{
    private readonly string? _filePath;

    /// <summary>
    /// Creates the settings, loading them from disk when a path is given.
    /// </summary>
    /// <param name="filePath">JSON file for persistence, or null to stay in memory.</param>
    public GameSettings(string? filePath = null)
    {
        _filePath = string.IsNullOrWhiteSpace(filePath) ? null : filePath;
        Load();
    }

    /// <summary>
    /// Gets or sets whether zero electron counts are drawn in the compound
    /// preview. Defaults to false: only non-zero counts are drawn.
    /// </summary>
    public bool ShowZeroElectrons { get; set; }

    /// <summary>
    /// Gets or sets whether UI and game animations are disabled. Defaults to
    /// false: animations play normally.
    /// </summary>
    public bool HideAnimations { get; set; }

    /// <summary>
    /// Gets or sets whether warning indicators and warning messages are hidden.
    /// Defaults to false: warnings are shown.
    /// </summary>
    public bool HideWarnings { get; set; }

    /// <summary>
    /// Writes the settings to disk when a file path is configured.
    /// </summary>
    public void Save()
    {
        if (_filePath is null) return;

        var directory = Path.GetDirectoryName(_filePath);
        if (!string.IsNullOrEmpty(directory)) Directory.CreateDirectory(directory);

        File.WriteAllText(_filePath, JsonSerializer.Serialize(
            new SettingsData(ShowZeroElectrons, HideAnimations, HideWarnings)));
    }

    private void Load()
    {
        if (_filePath is null || !File.Exists(_filePath)) return;

        try
        {
            var data = JsonSerializer.Deserialize<SettingsData>(File.ReadAllText(_filePath));
            if (data is null) return;

            ShowZeroElectrons = data.ShowZeroElectrons;
            HideAnimations = data.HideAnimations;
            HideWarnings = data.HideWarnings;
        }
        catch (JsonException)
        {
            // A corrupt settings file keeps the defaults.
        }
        catch (IOException)
        {
            // An unreadable settings file keeps the defaults.
        }
    }

    private sealed record SettingsData(bool ShowZeroElectrons, bool HideAnimations, bool HideWarnings);
}
