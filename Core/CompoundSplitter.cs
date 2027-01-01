// File: CompoundSplitter.cs
// Purpose: Placeable CSP (Compound Splitter) component that breaks one bridge bond
//          in a compound into two pieces on fixed output roles.
// Spec: Section 3.5.1 - Split; Section 4.12 - Compound Splitter (CSP)
// Part of: Elemental Synthesis - Game Specification

using System;
using System.Collections.Generic;
using System.Linq;

namespace ElementalSynthesis.Core;

/// <summary>
/// Result of splitting a compound by breaking one bridge bond.
/// </summary>
public sealed class CompoundSplitResult
{
    /// <summary>Whether the split attempt was valid.</summary>
    public bool Success { get; }

    /// <summary>The original compound supplied to the operation.</summary>
    public Compound Input { get; }

    /// <summary>
    /// The resulting pieces. A successful split has two pieces in fixed output
    /// role order; a compound with no bridge passes through as one piece.
    /// A single-atom piece is represented as one-atom matter.
    /// </summary>
    public IReadOnlyList<Compound> Pieces { get; }

    /// <summary>Whether the compound was split into two pieces.</summary>
    public bool DidSplit => Success && Pieces.Count == 2;

    /// <summary>The piece routed to output role 1 (first piece).</summary>
    public Compound? Piece1 => Pieces.Count > 0 ? Pieces[0] : null;

    /// <summary>The piece routed to output role 2 (second piece), when present.</summary>
    public Compound? Piece2 => Pieces.Count > 1 ? Pieces[1] : null;

    private CompoundSplitResult(bool success, Compound input, IReadOnlyList<Compound> pieces)
    {
        Success = success;
        Input = input;
        Pieces = pieces;
    }

    internal static CompoundSplitResult Failed(Compound input) =>
        new(false, input, Array.Empty<Compound>());

    internal static CompoundSplitResult PassThrough(Compound input, Compound piece) =>
        new(true, input, new[] { piece });

    internal static CompoundSplitResult Split(Compound input, Compound first, Compound second) =>
        new(true, input, new[] { first, second });
}

/// <summary>
/// Placeable Compound Splitter. Accepts one compound and breaks one bridge bond
/// into two normalized pieces on two fixed output roles (piece 1 / piece 2).
/// If several bridge bonds exist, one is chosen uniformly at random. Compounds
/// without a bridge pass through unchanged on piece 1.
/// </summary>
public class CompoundSplitter : Component
{
    /// <summary>Maximum number of compounds buffered on the input.</summary>
    public const int InputCapacity = 16;

    /// <summary>Maximum number of pieces buffered per output role.</summary>
    public const int OutputCapacity = 16;

    private readonly Queue<Compound> _inputQueue = new();
    private readonly Queue<Compound>[] _outputQueues = { new(), new() };

    /// <summary>Gets the number of compounds waiting on the input.</summary>
    public int InputCount => _inputQueue.Count;

    /// <summary>Gets the total number of pieces waiting on both outputs.</summary>
    public int OutputCount => _outputQueues[0].Count + _outputQueues[1].Count;

    /// <summary>Gets whether the input queue has room for another compound.</summary>
    public bool HasInputRoom => _inputQueue.Count < InputCapacity;

    /// <summary>Gets whether the component has no pending input or output items.</summary>
    public bool IsIdle => _inputQueue.Count == 0 && OutputCount == 0;

    /// <summary>Gets the last piece routed to output role 1.</summary>
    public Compound? LastPiece1 { get; private set; }

    /// <summary>Gets the last piece routed to output role 2, when a split occurred.</summary>
    public Compound? LastPiece2 { get; private set; }

    /// <summary>Creates a Compound Splitter at a grid position.</summary>
    /// <param name="position">The grid position.</param>
    /// <param name="rotation">The component rotation in degrees.</param>
    public CompoundSplitter((int X, int Y) position, int rotation = 0)
        : base("CSP", 1, position, rotation,
            inputs: (1, 1, 1, 1), outputs: (1, 1, 1, 1), maxConnectors: 3)
    {
        State = ComponentState.Idle;
    }

    /// <summary>Enqueues a compound for splitting.</summary>
    /// <param name="matter">The compound to split.</param>
    public void EnqueueInput(Compound matter)
    {
        ArgumentNullException.ThrowIfNull(matter);
        _inputQueue.Enqueue(matter);
        ProcessAvailable();
    }

    /// <summary>Gets the number of pieces queued on one fixed output role (0 = piece 1, 1 = piece 2).</summary>
    /// <param name="outputIndex">The fixed output role index.</param>
    /// <returns>The queued piece count, or 0 for an invalid index.</returns>
    public int OutputCountAt(int outputIndex) =>
        outputIndex is 0 or 1 ? _outputQueues[outputIndex].Count : 0;

    /// <summary>Returns the oldest piece on one output role without removing it.</summary>
    /// <param name="outputIndex">The fixed output role index (0 = piece 1, 1 = piece 2).</param>
    /// <param name="matter">The oldest queued piece, or null when empty.</param>
    /// <returns>true when a piece is queued.</returns>
    public bool TryPeekOutput(int outputIndex, out Compound? matter)
    {
        if (outputIndex is < 0 or > 1 || _outputQueues[outputIndex].Count == 0)
        {
            matter = null;
            return false;
        }

        matter = _outputQueues[outputIndex].Peek();
        return true;
    }

    /// <summary>Attempts to dequeue a piece from one fixed output role.</summary>
    /// <param name="outputIndex">The fixed output role index (0 = piece 1, 1 = piece 2).</param>
    /// <param name="matter">The dequeued piece, or null when empty.</param>
    /// <returns>true when a piece was dequeued.</returns>
    public bool TryTakeOutput(int outputIndex, out Compound? matter)
    {
        if (outputIndex is < 0 or > 1 || _outputQueues[outputIndex].Count == 0)
        {
            matter = null;
            return false;
        }

        matter = _outputQueues[outputIndex].Dequeue();
        ProcessAvailable();
        return true;
    }

    /// <summary>Puts an undelivered piece back at the front of its output role.</summary>
    /// <param name="outputIndex">The fixed output role index (0 = piece 1, 1 = piece 2).</param>
    /// <param name="matter">The piece to restore.</param>
    public void RequeueOutput(int outputIndex, Compound matter)
    {
        ArgumentNullException.ThrowIfNull(matter);
        if (outputIndex is < 0 or > 1)
            throw new ArgumentOutOfRangeException(nameof(outputIndex));

        var queue = _outputQueues[outputIndex];
        var existing = queue.ToArray();
        queue.Clear();
        queue.Enqueue(matter);
        foreach (var item in existing) queue.Enqueue(item);
        UpdateState();
    }

    /// <summary>Processes queued compounds when output capacity is available.</summary>
    /// <param name="elapsedSeconds">Elapsed time in seconds; splitting itself is immediate.</param>
    public void Update(double elapsedSeconds)
    {
        if (!double.IsFinite(elapsedSeconds) || elapsedSeconds < 0) return;
        ProcessAvailable();
    }

    /// <summary>
    /// Finds every bridge bond in a compound. A bond is a bridge when removing
    /// it leaves exactly two connected groups of atoms.
    /// </summary>
    /// <param name="compound">The compound to inspect.</param>
    /// <returns>The bridge bonds in their existing order.</returns>
    public static IReadOnlyList<CompoundBond> FindBridgeBonds(Compound compound)
    {
        ArgumentNullException.ThrowIfNull(compound);

        var bridges = new List<CompoundBond>();
        for (var index = 0; index < compound.Bonds.Count; index++)
        {
            if (BuildGroups(compound, index).Count == 2)
                bridges.Add(compound.Bonds[index]);
        }
        return bridges;
    }

    /// <summary>
    /// Splits a compound by breaking one randomly chosen bridge bond. Compounds
    /// without a bridge pass through unchanged as one piece.
    /// </summary>
    /// <param name="compound">The compound to split.</param>
    /// <param name="random">Optional random source for choosing among bridge bonds.</param>
    /// <returns>The split result or a single pass-through piece.</returns>
    public static CompoundSplitResult Split(Compound compound, Random? random = null)
    {
        ArgumentNullException.ThrowIfNull(compound);

        var bridges = FindBridgeBonds(compound);
        if (bridges.Count == 0)
            return CompoundSplitResult.PassThrough(compound, Clone(compound));

        var selected = bridges[(random ?? Random.Shared).Next(bridges.Count)];
        return SplitBond(compound, selected);
    }

    /// <summary>
    /// Splits a compound by breaking the specified bridge bond. A non-bridge or
    /// unknown bond fails without producing pieces.
    /// </summary>
    /// <param name="compound">The compound to split.</param>
    /// <param name="bond">The bridge bond to break.</param>
    /// <returns>The split result, or a failed result when the bond is not a bridge.</returns>
    public static CompoundSplitResult SplitBond(Compound compound, CompoundBond bond)
    {
        ArgumentNullException.ThrowIfNull(compound);
        ArgumentNullException.ThrowIfNull(bond);

        var bondIndex = FindBondIndex(compound, bond);
        if (bondIndex < 0) return CompoundSplitResult.Failed(compound);

        var groups = BuildGroups(compound, bondIndex);
        if (groups.Count != 2) return CompoundSplitResult.Failed(compound);

        var origin = compound.Atoms
            .OrderByDescending(atom => atom.Y)
            .ThenBy(atom => atom.X)
            .First();
        var originPosition = (origin.X, origin.Y);
        var firstGroup = groups[0].Contains(originPosition) ? groups[0] : groups[1];
        var secondGroup = groups[0].Contains(originPosition) ? groups[1] : groups[0];

        var first = BuildPiece(compound, firstGroup, bondIndex);
        var second = BuildPiece(compound, secondGroup, bondIndex);
        return CompoundSplitResult.Split(compound, first, second);
    }

    private void ProcessAvailable()
    {
        while (_inputQueue.Count > 0)
        {
            if (_outputQueues[0].Count >= OutputCapacity) break;

            var input = _inputQueue.Peek();
            var result = Split(input);
            if (!result.Success)
            {
                _inputQueue.Dequeue();
                continue;
            }

            if (result.Pieces.Count > 1 && _outputQueues[1].Count >= OutputCapacity) break;
            _inputQueue.Dequeue();

            if (result.Pieces.Count == 1)
            {
                var piece = result.Pieces[0];
                _outputQueues[0].Enqueue(piece);
                LastPiece1 = piece;
                LastPiece2 = null;
                MarkProcessed(piece);
            }
            else
            {
                var first = result.Pieces[0];
                var second = result.Pieces[1];
                _outputQueues[0].Enqueue(first);
                _outputQueues[1].Enqueue(second);
                LastPiece1 = first;
                LastPiece2 = second;
                MarkProcessed(first, ActionFor(first));
                MarkProcessed(second, ActionFor(second));
            }
        }

        UpdateState();
    }

    private void UpdateState()
    {
        State = _inputQueue.Count > 0 || OutputCount > 0
            ? ComponentState.WaitingOutput
            : ComponentState.Idle;
    }

    private static string ActionFor(Compound piece) =>
        piece.Atoms.Count == 1 ? ProducedAtomAction : ProducedCompoundAction;

    private static int FindBondIndex(Compound compound, CompoundBond bond)
    {
        for (var index = 0; index < compound.Bonds.Count; index++)
        {
            if (SameBond(compound.Bonds[index], bond)) return index;
        }
        return -1;
    }

    private static bool SameBond(CompoundBond first, CompoundBond second)
    {
        if (first.Strength != second.Strength) return false;
        return (first.From == second.From && first.To == second.To)
            || (first.From == second.To && first.To == second.From);
    }

    private static List<HashSet<(int X, int Y)>> BuildGroups(Compound compound, int removedBondIndex)
    {
        var positions = new List<(int X, int Y)>();
        var known = new HashSet<(int X, int Y)>();
        foreach (var atom in compound.Atoms)
        {
            var position = (atom.X, atom.Y);
            if (known.Add(position)) positions.Add(position);
        }

        var adjacency = positions.ToDictionary(position => position, _ => new List<(int X, int Y)>());
        for (var index = 0; index < compound.Bonds.Count; index++)
        {
            if (index == removedBondIndex) continue;
            var bond = compound.Bonds[index];
            if (!known.Contains(bond.From) || !known.Contains(bond.To)) continue;
            adjacency[bond.From].Add(bond.To);
            adjacency[bond.To].Add(bond.From);
        }

        var groups = new List<HashSet<(int X, int Y)>>();
        var visited = new HashSet<(int X, int Y)>();
        foreach (var position in positions)
        {
            if (!visited.Add(position)) continue;
            var group = new HashSet<(int X, int Y)> { position };
            var queue = new Queue<(int X, int Y)>();
            queue.Enqueue(position);
            while (queue.Count > 0)
            {
                var current = queue.Dequeue();
                foreach (var neighbor in adjacency[current])
                {
                    if (!visited.Add(neighbor)) continue;
                    group.Add(neighbor);
                    queue.Enqueue(neighbor);
                }
            }
            groups.Add(group);
        }
        return groups;
    }

    private static Compound BuildPiece(Compound source, HashSet<(int X, int Y)> group, int removedBondIndex)
    {
        var piece = new Compound(source.Notation);
        foreach (var atom in source.Atoms)
        {
            if (!group.Contains((atom.X, atom.Y))) continue;
            piece.Atoms.Add(new PositionedAtom(CloneAtom(atom.Atom), atom.X, atom.Y));
        }

        for (var index = 0; index < source.Bonds.Count; index++)
        {
            if (index == removedBondIndex) continue;
            var bond = source.Bonds[index];
            if (group.Contains(bond.From) && group.Contains(bond.To))
                piece.Bonds.Add(new CompoundBond(bond.From, bond.To, bond.Strength));
        }

        piece.Normalize();
        return piece;
    }

    private static Compound Clone(Compound source)
    {
        var copy = new Compound(source.Notation);
        foreach (var atom in source.Atoms)
            copy.Atoms.Add(new PositionedAtom(CloneAtom(atom.Atom), atom.X, atom.Y));
        foreach (var bond in source.Bonds)
            copy.Bonds.Add(new CompoundBond(bond.From, bond.To, bond.Strength));
        return copy;
    }

    private static Atom CloneAtom(Atom atom) =>
        new(atom.Top, atom.Right, atom.Bottom, atom.Left, atom.NucleusNumber);

    public override string ToString() =>
        $"CompoundSplitter(Position=({Position.X},{Position.Y}), Input={InputCount}, Outputs={OutputCountAt(0)}/{OutputCountAt(1)})";
}
