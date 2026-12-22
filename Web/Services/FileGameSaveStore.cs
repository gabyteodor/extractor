// File: FileGameSaveStore.cs
// Purpose: Stores per-user game snapshots as JSON files on the server.
// Part of: Elemental Synthesis - Game Specification

using ElementalSynthesis.Application.Services;
using ElementalSynthesis.Core;

namespace ElementalSynthesis.Web.Services;

/// <summary>
/// Persists one game save per user under a root directory, writing atomically
/// so a crash cannot leave a half-written save.
/// </summary>
public sealed class FileGameSaveStore : IGameSaveStore
{
    private readonly string _rootPath;
    private readonly ILogger<FileGameSaveStore> _logger;

    /// <summary>
    /// Creates the store.
    /// </summary>
    /// <param name="rootPath">Directory that holds one JSON file per user.</param>
    /// <param name="logger">Logger for read/write failures.</param>
    public FileGameSaveStore(string rootPath, ILogger<FileGameSaveStore> logger)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(rootPath);
        _rootPath = rootPath;
        _logger = logger;
    }

    /// <summary>
    /// The file used for a user's save.
    /// </summary>
    public string GetPath(string userId)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(userId);
        return Path.Combine(_rootPath, $"{userId}.json");
    }

    /// <inheritdoc />
    public GameSaveData? Load(string userId)
    {
        var path = GetPath(userId);
        if (!File.Exists(path)) return null;

        try
        {
            return GameSaveSerializer.Deserialize(File.ReadAllText(path));
        }
        catch (Exception exception)
        {
            _logger.LogError(exception, "Could not load the game save for user {UserId}.", userId);
            return null;
        }
    }

    /// <inheritdoc />
    public bool Save(string userId, GameSaveData data)
    {
        ArgumentNullException.ThrowIfNull(data);
        var path = GetPath(userId);

        try
        {
            Directory.CreateDirectory(_rootPath);
            var json = GameSaveSerializer.Serialize(data);
            var temporary = $"{path}.{Guid.NewGuid():N}.tmp";
            File.WriteAllText(temporary, json);
            File.Move(temporary, path, overwrite: true);
            return true;
        }
        catch (Exception exception)
        {
            _logger.LogError(exception, "Could not save the game for user {UserId}.", userId);
            return false;
        }
    }
}
