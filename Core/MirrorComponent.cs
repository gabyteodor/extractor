// File: MirrorComponent.cs
// Purpose: Placeable MIR (Atom Mirror) component that swaps Top and Bottom electrons.
// Part of: Elemental Synthesis - Game Specification

using System;
using System.Collections.Generic;
using System.Linq;

namespace ElementalSynthesis.Core;

public class MirrorComponent : Component
{
    private const int OutputCapacity = 16;

    private readonly Queue<Compound> _inputQueue = new();
    private readonly Queue<Compound> _outputQueue = new();

    public Compound? LastTransformed { get; private set; }

    public int PendingCount => _inputQueue.Count;
    public int InputCount => _inputQueue.Count;
    public int OutputCount => _outputQueue.Count;
    public bool IsIdle => _outputQueue.Count < OutputCapacity;

    public MirrorComponent((int X, int Y) position, int rotation = 0)
        : base("MIR", 1, position, rotation,
            inputs: (1, 1, 1, 1), outputs: (1, 1, 1, 1), maxConnectors: 2)
    {
        TypeId = "MIR";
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
        if (_outputQueue.Count == 0) { matter = null; return false; }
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
                var transformed = new Atom(atom.Bottom, atom.Left, atom.Top, atom.Right, atom.NucleusNumber);
                var result = new Compound(transformed);
                _outputQueue.Enqueue(result);
                LastTransformed = result;
                MarkProcessed(result);
            }
        }

        State = _outputQueue.Count >= OutputCapacity ? ComponentState.WaitingOutput
            : _inputQueue.Count > 0 ? ComponentState.WaitingInput
            : ComponentState.Idle;
    }

    public override string ToString() =>
        $"MirrorComponent(Position=({Position.X},{Position.Y}), Last={LastTransformed})";
}

public class AtomMirror : MirrorComponent
{
    public AtomMirror((int X, int Y) position, int rotation = 0) : base(position, rotation) { }
}

public class AtomMirrorComponent : MirrorComponent
{
    public AtomMirrorComponent((int X, int Y) position, int rotation = 0) : base(position, rotation) { }
}

public class Mirror : MirrorComponent
{
    public Mirror((int X, int Y) position, int rotation = 0) : base(position, rotation) { }
}
