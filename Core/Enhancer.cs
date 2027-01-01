// File: Enhancer.cs
// Purpose: Placeable EH (Electron Enhancer) component that converts 10 identical atoms into one enhanced atom.
// Spec: Section 4.4 - Enhancer Components
// Part of: Elemental Synthesis - Game Specification

using System;
using System.Collections.Generic;

namespace ElementalSynthesis.Core;

/// <summary>
/// Placeable Electron Enhancer component. The first atom becomes the template.
/// Every following atom that is identical to the template (same nucleus and same
/// electron configuration) is consumed; a non-matching atom is discarded and
/// becomes the new template. After 10 identical atoms, 1 enhanced atom is produced
/// with an extra electron on the Top area (capped at 4). The remaining electron
/// areas and the nucleus are unchanged.
/// </summary>
public class EnhancerComponent : Component
{
    /// <summary>
    /// Number of identical input atoms consumed to produce one enhanced atom.
    /// </summary>
    public const int RequiredInputUnits = 10;

    private const int OutputCapacity = 16;

    private readonly Queue<Compound> _inputQueue = new();
    private readonly Queue<Compound> _outputQueue = new();
    private Atom? _templateAtom;

    /// <summary>
    /// Gets the atom currently used as the batch template, or null when no batch is in progress.
    /// </summary>
    public Atom? TemplateAtom => _templateAtom;

    /// <summary>
    /// Gets the template as a single-atom compound for preview rendering, or null when idle.
    /// </summary>
    public Compound? Template => _templateAtom is null ? null : new Compound(_templateAtom);

    /// <summary>
    /// Gets how many identical atoms the current template has collected (including itself).
    /// </summary>
    public int TemplateCount { get; private set; }

    /// <summary>
    /// Gets the last atom transformed by this component.
    /// </summary>
    public Compound? LastTransformed { get; private set; }

    /// <summary>
    /// Gets the number of atoms currently held (buffered input plus the template batch).
    /// </summary>
    public int PendingCount => _inputQueue.Count + TemplateCount;

    /// <summary>
    /// Alias for <see cref="PendingCount"/>.
    /// </summary>
    public int InputCount => PendingCount;

    public int OutputCount => _outputQueue.Count;
    public bool IsIdle => _outputQueue.Count < OutputCapacity;

    public EnhancerComponent((int X, int Y) position, int rotation = 0)
        : base("EH", 10, position, rotation,
            inputs: (1, 1, 1, 1), outputs: (1, 1, 1, 1), maxConnectors: 2)
    {
        TypeId = "EH";
        Tier = 10;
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

    /// <summary>
    /// Adds one electron to the Top area, capped at 4.
    /// Other electron areas and the nucleus number are unchanged.
    /// </summary>
    /// <param name="atom">The atom to enhance.</param>
    /// <returns>A new enhanced atom.</returns>
    public static Atom Transform(Atom atom)
    {
        ArgumentNullException.ThrowIfNull(atom);
        return new Atom(Math.Min(atom.Top + 1, 4), atom.Right, atom.Bottom, atom.Left, atom.NucleusNumber);
    }

    private void ProcessAvailable()
    {
        while (_outputQueue.Count < OutputCapacity && _inputQueue.Count > 0)
        {
            var item = _inputQueue.Dequeue();
            var atom = item.Atoms.Count > 0 ? item.Atoms[0].Atom : null;
            if (atom is null) continue;

            if (_templateAtom is null)
            {
                // First atom of a batch: it becomes the template.
                _templateAtom = atom;
                TemplateCount = 1;
            }
            else if (_templateAtom.SameAs(atom))
            {
                // Matching atom: consume it into the batch.
                TemplateCount++;
            }
            else
            {
                // Non-matching atom: discard the old template and start over with this atom.
                _templateAtom = atom;
                TemplateCount = 1;
            }

            if (TemplateCount >= RequiredInputUnits)
            {
                var result = new Compound(Transform(_templateAtom));
                _outputQueue.Enqueue(result);
                LastTransformed = result;
                MarkProcessed(result, Component.ProducedAtomAction);
                _templateAtom = null;
                TemplateCount = 0;
            }
        }

        State = _outputQueue.Count >= OutputCapacity ? ComponentState.WaitingOutput
            : _templateAtom is not null || _inputQueue.Count > 0 ? ComponentState.WaitingInput
            : ComponentState.Idle;
    }

    public override string ToString() =>
        $"EnhancerComponent(Position=({Position.X},{Position.Y}), Template={TemplateCount}/{RequiredInputUnits}, Output={OutputCount})";
}

/// <summary>
/// Short-name alias for the Electron Enhancer component.
/// </summary>
public class Enhancer : EnhancerComponent
{
    public Enhancer((int X, int Y) position, int rotation = 0) : base(position, rotation) { }
}
