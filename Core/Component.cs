using System;
using System.Collections.Generic;

// File: Component.cs
// Purpose: Base Component class with state machine and rotation handling.
// Part of: Elemental Synthesis - Game Specification

namespace ElementalSynthesis.Core;

/// <summary>
/// Component state machine states.
/// </summary>
public enum ComponentState
{
    /// <summary>
    /// Component is idle and ready to start processing.
    /// </summary>
    Idle,

    /// <summary>
    /// Component is currently processing.
    /// </summary>
    Processing,

    /// <summary>
    /// Component is waiting for input.
    /// </summary>
    WaitingInput,

    /// <summary>
    /// Component is waiting for output.
    /// </summary>
    WaitingOutput,

    /// <summary>
    /// Component has encountered an error.
    /// </summary>
    Error
}

/// <summary>
/// Base class for all game components.
/// </summary>
public class Component
{
    /// <summary>
    /// Log action used when a component successfully creates or modifies a compound.
    /// </summary>
    public const string ProducedCompoundAction = "Produced compound";

    /// <summary>
    /// Log action used when a component successfully creates an atom.
    /// </summary>
    public const string ProducedAtomAction = "Produced atom";

    /// <summary>
    /// Unique identifier for the component type.
    /// </summary>
    public string TypeId { get; set; }

    /// <summary>
    /// Tier of the component (affects cost and capabilities).
    /// </summary>
    public int Tier { get; set; }

    /// <summary>
    /// Grid position of the component.
    /// </summary>
    public (int X, int Y) Position { get; set; }

    /// <summary>
    /// Rotation of the component (0, 90, 180, 270 degrees).
    /// </summary>
    public int Rotation { get; set; } // 0, 90, 180, 270

    /// <summary>
    /// Input electron areas required for processing.
    /// </summary>
    public (int Top, int Right, int Bottom, int Left) Inputs { get; set; }

    /// <summary>
    /// Output electron areas produced by the component.
    /// </summary>
    public (int Top, int Right, int Bottom, int Left) Outputs { get; set; }

    /// <summary>
    /// Maximum total connectors this component can have across all sides.
    /// </summary>
    public int MaxConnectors { get; set; }

    /// <summary>
    /// Current state of the component.
    /// </summary>
    public ComponentState State { get; set; }

    /// <summary>
    /// Whether the component is locked. A locked component cannot be moved or deleted.
    /// </summary>
    public bool IsLocked { get; set; }

    /// <summary>
    /// Money paid to acquire this component instance. Selling refunds 100% of
    /// this amount. Starter and legacy components default to zero.
    /// </summary>
    public double PurchasePrice { get; set; }

    /// <summary>
    /// Gets the last item processed by this component, when one exists.
    /// </summary>
    public Compound? LastProcessed { get; protected set; }

    /// <summary>
    /// Gets the time at which <see cref="LastProcessed"/> was produced.
    /// </summary>
    public DateTimeOffset? LastProcessedAt { get; protected set; }

    /// <summary>
    /// The processing log for this component: one entry per processed item,
    /// with a timestamp and a description of what happened (including the
    /// compound/atom involved).
    /// </summary>
    public List<ComponentLogEntry> Log { get; } = new();

    /// <summary>Alias for <see cref="Log"/>.</summary>
    public List<ComponentLogEntry> Logs => Log;

    /// <summary>Alias for <see cref="Log"/>.</summary>
    public List<ComponentLogEntry> ProcessingLog => Log;

    /// <summary>Alias for <see cref="Log"/>.</summary>
    public List<ComponentLogEntry> History => Log;

    /// <summary>Alias for <see cref="Log"/>.</summary>
    public List<ComponentLogEntry> EventLog => Log;

    /// <summary>Alias for <see cref="Log"/>.</summary>
    public List<ComponentLogEntry> Events => Log;

    /// <summary>
    /// Records an item as the most recently processed item and appends a log entry.
    /// </summary>
    /// <param name="matter">The item that was just processed.</param>
    /// <param name="action">Optional description of what happened; defaults to "Processed".</param>
    protected void MarkProcessed(Compound matter, string? action = null)
    {
        ArgumentNullException.ThrowIfNull(matter);
        LastProcessed = matter;
        LastProcessedAt = DateTimeOffset.UtcNow;
        Log.Add(new ComponentLogEntry(LastProcessedAt.Value, action ?? "Processed", matter));
    }

    /// <summary>Appends a log entry with the supplied description and matter.</summary>
    public void AddLogEntry(string action, Compound? matter = null)
    {
        Log.Add(new ComponentLogEntry(DateTimeOffset.UtcNow, action, matter));
    }

    /// <summary>Alias for <see cref="AddLogEntry"/>.</summary>
    public void AddLog(string action, Compound? matter = null) => AddLogEntry(action, matter);

    /// <summary>Alias for <see cref="AddLogEntry"/>.</summary>
    public void Record(string action, Compound? matter = null) => AddLogEntry(action, matter);

    /// <summary>Alias for <see cref="AddLogEntry"/>.</summary>
    public void LogEvent(string action, Compound? matter = null) => AddLogEntry(action, matter);

    /// <summary>Alias for <see cref="AddLogEntry"/>.</summary>
    public void WriteLog(string action, Compound? matter = null) => AddLogEntry(action, matter);

    /// <summary>
    /// Creates a new Component with the specified properties.
    /// </summary>
    /// <param name="typeId">The component type identifier.</param>
    /// <param name="tier">The component tier.</param>
    /// <param name="position">The grid position (X, Y).</param>
    /// <param name="rotation">The rotation in degrees (0, 90, 180, 270).</param>
    /// <param name="inputs">The required electron inputs per side.</param>
    /// <param name="outputs">The produced electron outputs per side.</param>
    /// <param name="maxConnectors">Maximum total connectors allowed on this component.</param>
    public Component(string typeId, int tier, (int X, int Y) position, int rotation,
        (int Top, int Right, int Bottom, int Left) inputs, (int Top, int Right, int Bottom, int Left) outputs,
        int maxConnectors = 4)
    {
        TypeId = typeId;
        Tier = tier;
        Position = position;
        Rotation = rotation;
        Inputs = inputs;
        Outputs = outputs;
        MaxConnectors = maxConnectors;
        State = ComponentState.Idle;
    }

    /// <summary>
    /// Rotates the component 90 degrees clockwise.
    /// </summary>
    public void RotateClockwise()
    {
        Rotation = (Rotation + 90) % 360;

        // Rotate inputs and outputs
        var (t, r, b, l) = Inputs;
        Inputs = (l, t, r, b); // Rotate inputs: Top←Left, Right←Top, Bottom←Right, Left←Bottom

        var (ot, or, ob, ol) = Outputs;
        Outputs = (ol, ot, or, ob); // Rotate outputs similarly
    }

    /// <summary>
    /// Rotates the component 90 degrees counter-clockwise.
    /// </summary>
    public void RotateCounterClockwise()
    {
        Rotation = (Rotation - 90 + 360) % 360;

        // Rotate inputs counter-clockwise
        var (t, r, b, l) = Inputs;
        Inputs = (r, b, l, t); // Rotate inputs: Top←Right, Right←Bottom, Bottom←Left, Left←Top

        var (ot, or, ob, ol) = Outputs;
        Outputs = (or, ob, ol, ot); // Rotate outputs similarly
    }

    /// <summary>
    /// Checks if the component can accept input on the specified side.
    /// </summary>
    /// <param name="side">The side to check.</param>
    /// <returns>true if the component can accept input on this side.</returns>
    public bool CanAcceptInput(string side)
    {
        return side switch
        {
            "Top" => Inputs.Top > 0,
            "Right" => Inputs.Right > 0,
            "Bottom" => Inputs.Bottom > 0,
            "Left" => Inputs.Left > 0,
            _ => false
        };
    }

    /// <summary>
    /// Checks if the component can produce output on the specified side.
    /// </summary>
    /// <param name="side">The side to check.</param>
    /// <returns>true if the component can produce output on this side.</returns>
    public bool CanOutput(string side)
    {
        return side switch
        {
            "Top" => Outputs.Top > 0,
            "Right" => Outputs.Right > 0,
            "Bottom" => Outputs.Bottom > 0,
            "Left" => Outputs.Left > 0,
            _ => false
        };
    }

    /// <summary>
    /// Transitions the component to a new state.
    /// </summary>
    /// <param name="newState">The new state to transition to.</param>
    public void TransitionTo(ComponentState newState)
    {
        State = newState;
    }

    public override string ToString()
    {
        return $"Component(TypeId={TypeId}, Tier={Tier}, Position=({Position.X},{Position.Y}), Rotation={Rotation}°, State={State})";
    }

    public bool Equals(Component? other)
    {
        if (other is null) return false;
        return TypeId == other.TypeId && Tier == other.Tier && Position.Equals(other.Position) && Rotation == other.Rotation && Inputs.Equals(other.Inputs) && Outputs.Equals(other.Outputs) && State == other.State && IsLocked == other.IsLocked;
    }

    public override bool Equals(object? obj)
    {
        return obj is Component other && Equals(other);
    }

    public override int GetHashCode()
    {
        return HashCode.Combine(TypeId, Tier, Position, Rotation, Inputs, Outputs, State, IsLocked);
    }
}