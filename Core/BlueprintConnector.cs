// File: BlueprintConnector.cs
// Purpose: A connector stored in a blueprint, with endpoints as component offsets.
// Part of: Elemental Synthesis - Game Specification

using System;
using System.Collections.Generic;

namespace ElementalSynthesis.Core;

/// <summary>
/// A connector inside a blueprint. Both endpoints are component offsets from
/// the blueprint origin; the routed cells are relative to the same origin and
/// are only used to draw the placement preview (placement re-routes).
/// </summary>
/// <param name="FromOffsetX">Source column offset.</param>
/// <param name="FromOffsetY">Source row offset.</param>
/// <param name="FromSide">Source port side.</param>
/// <param name="ToOffsetX">Target column offset.</param>
/// <param name="ToOffsetY">Target row offset.</param>
/// <param name="ToSide">Target port side.</param>
/// <param name="Cells">Routed cells relative to the blueprint origin.</param>
/// <param name="OutputIndex">Fixed output role slot, or -1 for legacy blueprints.</param>
public sealed record BlueprintConnector(
    int FromOffsetX, int FromOffsetY, PortSide FromSide,
    int ToOffsetX, int ToOffsetY, PortSide ToSide,
    IReadOnlyList<(int X, int Y)> Cells,
    int OutputIndex = Connector.UnspecifiedOutputIndex)
{
    /// <summary>
    /// Creates a connector without a stored route.
    /// </summary>
    public BlueprintConnector(
        int fromOffsetX, int fromOffsetY, PortSide fromSide,
        int toOffsetX, int toOffsetY, PortSide toSide)
        : this(fromOffsetX, fromOffsetY, fromSide, toOffsetX, toOffsetY, toSide, Array.Empty<(int X, int Y)>())
    {
    }
}
