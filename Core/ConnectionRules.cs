// File: ConnectionRules.cs
// Purpose: Validates connector direction, payload compatibility, and port capacities.
// Spec: Section 5 - Connections and Transformation
// Part of: Elemental Synthesis - Game Specification

using System;
using System.Collections.Generic;
using System.Linq;

namespace ElementalSynthesis.Core;

/// <summary>
/// Defines which component outputs can feed which component inputs.
/// </summary>
public static class ConnectionRules
{
    [Flags]
    private enum PortPayload
    {
        None = 0,
        Electron = 1,
        Nucleus = 2,
        Atom = 4,
        Compound = 8,
        Matter = Atom | Compound
    }

    /// <summary>
    /// Checks whether a new output-to-input connector is valid without routing it.
    /// </summary>
    /// <param name="grid">The grid containing both components.</param>
    /// <param name="existing">The connectors already in the game state.</param>
    /// <param name="from">The output component position.</param>
    /// <param name="fromSide">The output port side.</param>
    /// <param name="to">The input component position.</param>
    /// <param name="toSide">The input port side.</param>
    /// <param name="error">A user-facing validation error when the connection is invalid.</param>
    /// <returns>true when the connection can be created.</returns>
    public static bool CanConnect(ComponentGrid grid, IEnumerable<Connector> existing,
        (int X, int Y) from, PortSide fromSide, (int X, int Y) to, PortSide toSide,
        out string? error)
    {
        ArgumentNullException.ThrowIfNull(grid);
        ArgumentNullException.ThrowIfNull(existing);

        error = null;
        if (from == to)
        {
            error = "Cannot connect a component to itself";
            return false;
        }

        var fromComponent = grid.GetAt(from.X, from.Y);
        var toComponent = grid.GetAt(to.X, to.Y);
        if (fromComponent is null || toComponent is null)
        {
            error = "Both connector endpoints must be placed components";
            return false;
        }

        if (!Enum.IsDefined(typeof(PortSide), fromSide) || !Enum.IsDefined(typeof(PortSide), toSide))
        {
            error = "Both connector endpoints must use valid port sides";
            return false;
        }

        if (Capacity(fromComponent.Outputs, fromSide) <= 0 || OutputPayload(fromComponent.TypeId) == PortPayload.None)
        {
            error = $"{fromComponent.TypeId} {fromSide} side is not an output port";
            return false;
        }

        if (Capacity(toComponent.Inputs, toSide) <= 0 || InputPayload(toComponent.TypeId) == PortPayload.None)
        {
            error = $"{toComponent.TypeId} {toSide} side is not an input port";
            return false;
        }

        var outputPayload = OutputPayload(fromComponent.TypeId);
        var inputPayload = InputPayload(toComponent.TypeId);
        if ((outputPayload & inputPayload) == PortPayload.None)
        {
            error = $"{toComponent.TypeId} cannot accept output from {fromComponent.TypeId}: incompatible port types";
            return false;
        }

        var connectors = existing as IReadOnlyCollection<Connector> ?? existing.ToArray();

        // A physical port cannot change direction after it has been connected.
        if (connectors.Any(c => c.To == from && c.ToSide == fromSide))
        {
            error = "The selected output port is already used as an input";
            return false;
        }

        if (connectors.Any(c => c.From == to && c.FromSide == toSide))
        {
            error = "The selected input port is already used as an output";
            return false;
        }

        // One output may split to many inputs, but an input has only one source.
        if (connectors.Any(c => c.To == to && c.ToSide == toSide))
        {
            error = "The selected input port already has a connector";
            return false;
        }

        if (toComponent.TypeId == "AP" && connectors.Any(c =>
                c.To == to && grid.GetAt(c.From.X, c.From.Y)?.TypeId == fromComponent.TypeId))
        {
            error = $"AP already has an input from {fromComponent.TypeId}";
            return false;
        }

        var inputCount = connectors.Count(c => c.To == to);
        if (inputCount >= InputLimit(toComponent.TypeId))
        {
            error = $"{toComponent.TypeId} is at its maximum input limit ({InputLimit(toComponent.TypeId)})";
            return false;
        }

        // CH needs atom-capable and compound-capable sources. Generic matter outputs
        // count as both; their actual items are checked again when delivered.
        if (toComponent.TypeId == "CH" && inputCount == 1)
        {
            var sourceTypes = connectors
                .Where(c => c.To == to)
                .Select(c => grid.GetAt(c.From.X, c.From.Y)?.TypeId)
                .Where(typeId => typeId is not null)
                .Cast<string>()
                .Append(fromComponent.TypeId)
                .ToList();
            var hasAtom = sourceTypes.Any(typeId => (OutputPayload(typeId) & PortPayload.Atom) != PortPayload.None);
            var hasCompound = sourceTypes.Any(typeId => (OutputPayload(typeId) & PortPayload.Compound) != PortPayload.None);
            if (!hasAtom || !hasCompound)
            {
                error = "CH requires one atom input and one compound input";
                return false;
            }
        }

        var outputCount = connectors.Count(c => c.From == from);
        if (outputCount >= OutputLimit(fromComponent.TypeId))
        {
            error = $"{fromComponent.TypeId} is at its maximum output limit ({OutputLimit(fromComponent.TypeId)})";
            return false;
        }

        var fromTotal = connectors.Count(c => c.From == from || c.To == from);
        if (fromTotal >= fromComponent.MaxConnectors)
        {
            error = $"{fromComponent.TypeId} is at its maximum connector limit ({fromComponent.MaxConnectors}).";
            return false;
        }

        var toTotal = connectors.Count(c => c.From == to || c.To == to);
        if (toTotal >= toComponent.MaxConnectors)
        {
            error = $"{toComponent.TypeId} is at its maximum connector limit ({toComponent.MaxConnectors}).";
            return false;
        }

        return true;
    }

    /// <summary>
    /// Checks whether matter is a single atom.
    /// </summary>
    /// <param name="matter">The matter to inspect.</param>
    /// <returns>true when the matter contains exactly one atom.</returns>
    public static bool IsAtom(Compound matter)
    {
        ArgumentNullException.ThrowIfNull(matter);
        return matter.Atoms.Count == 1;
    }

    /// <summary>
    /// Checks whether matter contains at least two atoms and is treated as a compound.
    /// </summary>
    /// <param name="matter">The matter to inspect.</param>
    /// <returns>true when the matter contains at least two atoms.</returns>
    public static bool IsCompound(Compound matter)
    {
        ArgumentNullException.ThrowIfNull(matter);
        return matter.Atoms.Count >= 2;
    }

    /// <summary>
    /// Checks whether a component input accepts atom matter.
    /// </summary>
    /// <param name="typeId">The target component type identifier.</param>
    /// <returns>true when the component's input payload includes atoms.</returns>
    public static bool AcceptsAtom(string typeId) =>
        (InputPayload(typeId) & PortPayload.Atom) != PortPayload.None;

    /// <summary>
    /// Checks whether a component input accepts compound matter.
    /// </summary>
    /// <param name="typeId">The target component type identifier.</param>
    /// <returns>true when the component's input payload includes compounds.</returns>
    public static bool AcceptsCompound(string typeId) =>
        (InputPayload(typeId) & PortPayload.Compound) != PortPayload.None;

    /// <summary>
    /// Checks whether a component input accepts the supplied atom or compound.
    /// </summary>
    /// <param name="typeId">The target component type identifier.</param>
    /// <param name="matter">The matter to deliver.</param>
    /// <returns>true when the matter's actual shape matches the input payload.</returns>
    public static bool AcceptsMatter(string typeId, Compound matter)
    {
        ArgumentNullException.ThrowIfNull(matter);
        var payload = InputPayload(typeId);
        return (IsAtom(matter) && (payload & PortPayload.Atom) != PortPayload.None)
            || (IsCompound(matter) && (payload & PortPayload.Compound) != PortPayload.None);
    }

    private static int Capacity((int Top, int Right, int Bottom, int Left) ports, PortSide side)
    {
        return side switch
        {
            PortSide.Top => ports.Top,
            PortSide.Right => ports.Right,
            PortSide.Bottom => ports.Bottom,
            PortSide.Left => ports.Left,
            _ => 0
        };
    }

    private static PortPayload InputPayload(string typeId)
    {
        return typeId switch
        {
            "AP" => PortPayload.Electron | PortPayload.Nucleus,
            "AA" or "AC" or "EF" or "NF" or "EH" or "FZ" or "ROT" or "MIR" or "REV" => PortPayload.Atom,
            "CNF" or "CLF" or "CCF" or "CBF" or "CSF" or "IF" or "CF" or "PM" or "LE" or "CE" or "CSP" => PortPayload.Compound,
            "CH" => PortPayload.Matter,
            "CON" or "SPL" => PortPayload.Matter,
            _ => PortPayload.None
        };
    }

    private static PortPayload OutputPayload(string typeId)
    {
        return typeId switch
        {
            "EE" => PortPayload.Electron,
            "CS" => PortPayload.Nucleus,
            "AP" or "AA" or "AC" or "EF" or "NF" or "EH" or "ROT" or "MIR" or "REV" => PortPayload.Atom,
            "CNF" or "CLF" or "CCF" or "CBF" or "CSF" or "IF" or "FZ" or "CF" or "PM" or "LE" or "CE" or "CH" => PortPayload.Compound,
            "CON" or "SPL" or "CSP" => PortPayload.Matter,
            _ => PortPayload.None
        };
    }

    private static int InputLimit(string typeId)
    {
        return typeId switch
        {
            "AP" or "AA" or "AC" or "FZ" or "CF" or "CH" => 2,
            "EE" or "CS" => 0,
            _ => 1
        };
    }

    /// <summary>
    /// Resolves a component's output connectors into their fixed role slots.
    /// Explicitly assigned slots keep their positions; legacy connectors without
    /// a slot fill the remaining slots in connector order.
    /// </summary>
    /// <param name="source">The source component position.</param>
    /// <param name="typeId">The source component type identifier.</param>
    /// <param name="existing">The connectors already in the game state.</param>
    /// <returns>An array whose entries are connectors or null for unoccupied role slots.</returns>
    public static Connector?[] GetOutputSlots((int X, int Y) source, string typeId,
        IEnumerable<Connector> existing)
    {
        ArgumentNullException.ThrowIfNull(typeId);
        ArgumentNullException.ThrowIfNull(existing);

        var limit = OutputLimit(typeId);
        var slots = new Connector?[limit];
        if (limit <= 0) return slots;

        var pending = new List<Connector>();
        foreach (var connector in existing)
        {
            if (connector.From != source) continue;

            if (connector.OutputIndex >= 0 && connector.OutputIndex < limit &&
                slots[connector.OutputIndex] is null)
            {
                slots[connector.OutputIndex] = connector;
            }
            else
            {
                pending.Add(connector);
            }
        }

        var next = 0;
        foreach (var connector in pending)
        {
            while (next < limit && slots[next] is not null) next++;
            if (next >= limit) break;
            slots[next++] = connector;
        }

        return slots;
    }

    /// <summary>
    /// Gets the lowest unoccupied output role slot for a source component.
    /// </summary>
    /// <param name="source">The source component position.</param>
    /// <param name="typeId">The source component type identifier.</param>
    /// <param name="existing">The connectors already in the game state.</param>
    /// <returns>The lowest free slot, or -1 when every output role is occupied.</returns>
    public static int FindFreeOutputIndex((int X, int Y) source, string typeId,
        IEnumerable<Connector> existing)
    {
        var slots = GetOutputSlots(source, typeId, existing);
        for (var index = 0; index < slots.Length; index++)
        {
            if (slots[index] is null) return index;
        }

        return Connector.UnspecifiedOutputIndex;
    }

    private static int OutputLimit(string typeId)
    {
        return typeId switch
        {
            "EE" => 4,
            "CS" => 1,
            "EF" or "NF" or "CNF" or "CLF" or "CCF" or "CBF" or "CSF" or "IF" or "SPL" or "CSP" => 2,
            "PM" => 3,
            _ => 1
        };
    }
}
