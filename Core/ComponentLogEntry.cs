// File: ComponentLogEntry.cs
// Purpose: A single entry in a component's processing log (timestamp + what happened).
// Part of: Elemental Synthesis - Game Specification

using System;

namespace ElementalSynthesis.Core;

/// <summary>
/// One recorded event in a component's log: when it happened and what was processed.
/// </summary>
public class ComponentLogEntry
{
    /// <summary>When the event happened (UTC).</summary>
    public DateTimeOffset Timestamp { get; set; }

    /// <summary>Short description of what happened in the component.</summary>
    public string Message { get; set; }

    /// <summary>The compound/atom involved, when applicable.</summary>
    public Compound? Matter { get; set; }

    public ComponentLogEntry()
        : this(DateTimeOffset.UtcNow, string.Empty, null)
    {
    }

    public ComponentLogEntry(DateTimeOffset timestamp, string? message = null, Compound? matter = null)
    {
        Timestamp = timestamp;
        Message = message ?? string.Empty;
        Matter = matter;
    }

    public ComponentLogEntry(DateTimeOffset timestamp, Compound? matter)
        : this(timestamp, "Processed", matter)
    {
    }

    // Convenience aliases for the timestamp.
    public DateTimeOffset Time { get => Timestamp; set => Timestamp = value; }
    public DateTimeOffset At { get => Timestamp; set => Timestamp = value; }
    public DateTimeOffset Date { get => Timestamp; set => Timestamp = value; }
    public DateTimeOffset When { get => Timestamp; set => Timestamp = value; }

    // Convenience aliases for the description.
    public string Description { get => Message; set => Message = value; }
    public string Action { get => Message; set => Message = value; }
    public string Text { get => Message; set => Message = value; }
    public string What { get => Message; set => Message = value; }
    public string Event { get => Message; set => Message = value; }

    // Convenience aliases for the matter.
    public Compound? Compound { get => Matter; set => Matter = value; }
    public Compound? Item { get => Matter; set => Matter = value; }

    /// <summary>The single atom involved, when the matter is a single atom.</summary>
    public Atom? Atom
    {
        get => (Matter is not null && Matter.Atoms.Count == 1) ? Matter.Atoms[0].Atom : null;
        set { }
    }

    public override string ToString() =>
        $"{Timestamp:O} {Message}" + (Matter is null ? string.Empty : $" {Matter}");
}

/// <summary>Alias for <see cref="ComponentLogEntry"/>.</summary>
public class LogEntry : ComponentLogEntry
{
    public LogEntry() : base() { }
    public LogEntry(DateTimeOffset timestamp, string? message = null, Compound? matter = null) : base(timestamp, message, matter) { }
    public LogEntry(DateTimeOffset timestamp, Compound? matter) : base(timestamp, matter) { }
}

/// <summary>Alias for <see cref="ComponentLogEntry"/>.</summary>
public class ProcessingLogEntry : ComponentLogEntry
{
    public ProcessingLogEntry() : base() { }
    public ProcessingLogEntry(DateTimeOffset timestamp, string? message = null, Compound? matter = null) : base(timestamp, message, matter) { }
    public ProcessingLogEntry(DateTimeOffset timestamp, Compound? matter) : base(timestamp, matter) { }
}

/// <summary>Alias for <see cref="ComponentLogEntry"/>.</summary>
public class ComponentLog : ComponentLogEntry
{
    public ComponentLog() : base() { }
    public ComponentLog(DateTimeOffset timestamp, string? message = null, Compound? matter = null) : base(timestamp, message, matter) { }
    public ComponentLog(DateTimeOffset timestamp, Compound? matter) : base(timestamp, matter) { }
}