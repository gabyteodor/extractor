// File: RotatorComponent.cs
// Purpose: Placeable ROT (Rotator) component that rotates an atom's electron areas.
// Part of: Elemental Synthesis - Game Specification

using System;
using System.Collections.Generic;
using System.Linq;

namespace ElementalSynthesis.Core;

/// <summary>
/// Placeable Rotator component. Rotates an atom's electron areas clockwise or
/// counter-clockwise and passes the transformed atom through.
/// </summary>
public class RotatorComponent : Component
{
    private const int OutputCapacity = 16;

    private readonly Queue<Compound> _inputQueue = new();
    private readonly Queue<Compound> _outputQueue = new();

    /// <summary>
    /// Gets or sets the rotation direction: "clockwise" or "counterclockwise".
    /// </summary>
    public string Direction { get; set; } = "clockwise";

    /// <summary>
    /// Gets or sets whether rotation is clockwise.
    /// </summary>
    public bool Clockwise
    {
        get => Direction == "clockwise";
        set => Direction = value ? "clockwise" : "counterclockwise";
    }

    /// <summary>
    /// Gets the last atom transformed by this component.
    /// </summary>
    public Compound? LastTransformed { get; private set; }

    public int PendingCount => _inputQueue.Count + (_outputQueue.Count > 0 ? 0 : 0);
    public int InputCount => _inputQueue.Count;
    public int OutputCount => _outputQueue.Count;
    public bool IsIdle => _outputQueue.Count < OutputCapacity;

    public RotatorComponent((int X, int Y) position, int rotation = 0)
        : base("ROT", 1, position, rotation,
            inputs: (1, 1, 1, 1), outputs: (1, 1, 1, 1), maxConnectors: 2)
    {
        TypeId = "ROT";
        Tier = 1;
        State = ComponentState.Idle;
    }

    public void EnqueueInput(Compound matter)
    {
        ArgumentNullException.ThrowIfNull(matter);
        _inputQueue.Enqueue(matter);
        ProcessAvailable();
    }

    public void EnqueueInput(Atom atom)
    {
        ArgumentNullException.ThrowIfNull(atom);
        EnqueueInput(new Compound(atom));
    }

    public bool TryTakeOutput(out Compound? matter)
    {
        if (_outputQueue.Count == 0)
        {
            matter = null;
            return false;
        }
        matter = _outputQueue.Dequeue();
        ProcessAvailable();
        return true;
    }

    public void Update(double elapsedSeconds)
    {
        if (!double.IsFinite(elapsedSeconds) || elapsedSeconds < 0) return;
        ProcessAvailable();
    }

    private void ProcessAvailable()
    {
        while (_inputQueue.Count > 0 && _outputQueue.Count < OutputCapacity)
        {
            var input = _inputQueue.Dequeue();
            var atom = input.Atoms.Count > 0 ? input.Atoms[0].Atom : null;
            if (atom is not null)
            {
                var transformed = Transform(atom);
                var result = new Compound(transformed);
                _outputQueue.Enqueue(result);
                LastTransformed = result;
                MarkProcessed(result);
            }
        }

        if (_outputQueue.Count >= OutputCapacity)
            State = ComponentState.WaitingOutput;
        else if (_inputQueue.Count > 0)
            State = ComponentState.WaitingInput;
        else
            State = ComponentState.Idle;
    }

    private Atom Transform(Atom atom)
    {
        return Direction?.ToLowerInvariant() == "counterclockwise"
            ? new Atom(atom.Left, atom.Top, atom.Right, atom.Bottom, atom.NucleusNumber)
            : new Atom(atom.Right, atom.Bottom, atom.Left, atom.Top, atom.NucleusNumber);
    }

    public override string ToString() =>
        $"RotatorComponent(Position=({Position.X},{Position.Y}), Direction={Direction}, Last={LastTransformed})";
}

public class Rotator : RotatorComponent
{
    public Rotator((int X, int Y) position, int rotation = 0) : base(position, rotation) { }
}
