// File: ConnectorNetworkValidator.cs
// Purpose: Validates persisted connector networks against live connection rules.
// Spec: Section 5 - Connections & Transformation
// Part of: Elemental Synthesis - Game Specification

using System;
using System.Collections.Generic;
using System.Linq;

namespace ElementalSynthesis.Core;

/// <summary>
/// Rebuilds fixed output roles and validates connectors restored from persistence.
/// </summary>
public static class ConnectorNetworkValidator
{
    /// <summary>
    /// Validates endpoints, port directions and payloads, connector limits, output
    /// role slots, duplicate connectors and reserved path cells. Legacy connectors
    /// receive the lowest free role while explicitly saved roles remain fixed.
    /// </summary>
    /// <param name="grid">The rebuilt grid containing every connector endpoint.</param>
    /// <param name="connectors">The connectors to validate, in creation order.</param>
    /// <param name="validatedConnectors">The validated connectors with all output roles assigned.</param>
    /// <returns>true when the complete network is valid.</returns>
    public static bool TryValidate(ComponentGrid grid, IEnumerable<Connector> connectors,
        out IReadOnlyList<Connector> validatedConnectors)
    {
        ArgumentNullException.ThrowIfNull(grid);
        ArgumentNullException.ThrowIfNull(connectors);

        var restored = connectors.ToList();
        validatedConnectors = Array.Empty<Connector>();
        var assigned = new List<Connector>();
        var explicitRoles = new HashSet<((int X, int Y) Source, int OutputIndex)>();

        // Reserve every explicit role before allocating legacy roles, regardless
        // of where the legacy connector appears in creation order.
        foreach (var connector in restored)
        {
            if (!Enum.IsDefined(typeof(PortSide), connector.FromSide)
                || !Enum.IsDefined(typeof(PortSide), connector.ToSide)
                || connector.OutputIndex < Connector.UnspecifiedOutputIndex)
            {
                return false;
            }

            if (connector.OutputIndex == Connector.UnspecifiedOutputIndex) continue;

            var source = grid.GetAt(connector.From.X, connector.From.Y);
            if (source is null) return false;
            var slotCount = ConnectionRules.GetOutputSlots(
                connector.From, source.TypeId, Array.Empty<Connector>()).Length;
            if (connector.OutputIndex >= slotCount
                || !explicitRoles.Add((connector.From, connector.OutputIndex)))
            {
                return false;
            }

            assigned.Add(connector);
        }

        for (var index = 0; index < restored.Count; index++)
        {
            var connector = restored[index];
            if (connector.OutputIndex >= 0) continue;

            var source = grid.GetAt(connector.From.X, connector.From.Y);
            if (source is null) return false;
            var outputIndex = ConnectionRules.FindFreeOutputIndex(
                connector.From, source.TypeId, assigned);
            if (outputIndex < 0) return false;

            restored[index] = connector with { OutputIndex = outputIndex };
            assigned.Add(restored[index]);
        }

        var accepted = new List<Connector>(restored.Count);
        var endpoints = new HashSet<((int X, int Y) From, PortSide FromSide,
            (int X, int Y) To, PortSide ToSide)>();
        var reservedCells = new HashSet<(int X, int Y)>();

        foreach (var connector in restored)
        {
            if (!endpoints.Add((connector.From, connector.FromSide, connector.To, connector.ToSide))
                || !ConnectionRules.CanConnect(grid, accepted,
                    connector.From, connector.FromSide, connector.To, connector.ToSide, out _))
            {
                return false;
            }

            foreach (var cell in connector.Cells)
            {
                if (grid.IsOccupied(cell.X, cell.Y) || !reservedCells.Add(cell)) return false;
            }

            accepted.Add(connector);
        }

        validatedConnectors = accepted;
        return true;
    }
}
