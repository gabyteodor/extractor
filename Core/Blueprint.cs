// File: Blueprint.cs
// Purpose: A named, reusable snapshot of configured components and their connections.
// Part of: Elemental Synthesis - Game Specification

using System;
using System.Collections.Generic;
using System.Linq;

namespace ElementalSynthesis.Core;

/// <summary>
/// A named group of configured component templates and the connectors between
/// them, stored with offsets relative to the blueprint's top-left origin.
/// </summary>
public sealed class Blueprint
{
    /// <summary>
    /// Creates a blueprint.
    /// </summary>
    /// <param name="name">The unique display name.</param>
    /// <param name="components">The configured component templates with their offsets.</param>
    /// <param name="connectors">The connectors between the templates.</param>
    /// <param name="savedAt">When the blueprint was saved; defaults to now.</param>
    public Blueprint(
        string name,
        IReadOnlyList<BlueprintComponent>? components = null,
        IReadOnlyList<BlueprintConnector>? connectors = null,
        DateTime? savedAt = null)
    {
        if (string.IsNullOrWhiteSpace(name)) throw new ArgumentException("A blueprint needs a name.", nameof(name));

        Name = name.Trim();
        Components = components ?? Array.Empty<BlueprintComponent>();
        Connectors = connectors ?? Array.Empty<BlueprintConnector>();
        SavedAt = savedAt ?? DateTime.Now;
    }

    /// <summary>
    /// The unique display name.
    /// </summary>
    public string Name { get; }

    /// <summary>
    /// The configured component templates with their offsets from the origin.
    /// </summary>
    public IReadOnlyList<BlueprintComponent> Components { get; }

    /// <summary>
    /// The connectors between the templates.
    /// </summary>
    public IReadOnlyList<BlueprintConnector> Connectors { get; }

    /// <summary>
    /// When the blueprint was saved.
    /// </summary>
    public DateTime SavedAt { get; }

    /// <summary>
    /// Returns a copy of this blueprint rotated 90° clockwise around its
    /// bounding box. Component templates are cloned and rotated, offsets and
    /// connector endpoints are remapped, and connector port sides follow the
    /// rotation. The original blueprint is never modified.
    /// </summary>
    /// <param name="quarterTurns">How many 90° clockwise turns to apply.</param>
    /// <returns>The rotated blueprint copy.</returns>
    public Blueprint RotatedClockwise(int quarterTurns = 1)
    {
        var result = this;
        for (var turn = 0; turn < quarterTurns % 4; turn++)
        {
            result = result.RotatedOnceClockwise();
        }

        return result;
    }

    private Blueprint RotatedOnceClockwise()
    {
        if (Components.Count == 0) return this;

        // A clockwise turn maps the bounding box (width × height) to
        // (height × width): (x, y) -> (height - 1 - y, x).
        var height = Components.Max(component => component.OffsetY) + 1;
        (int X, int Y) Rotate(int x, int y) => (height - 1 - y, x);

        var components = Components.Select(component =>
        {
            var template = ComponentCloner.CreateFreshCopy(component.Template, (0, 0));
            template.RotateClockwise();

            // The stabilizer derives its single output port from OutputSide,
            // which the base rotation does not update.
            if (template is CoreStabilizer stabilizer)
            {
                stabilizer.SetOutputSide(OutputSideOf(stabilizer.Outputs));
            }

            var (x, y) = Rotate(component.OffsetX, component.OffsetY);
            return new BlueprintComponent(template, x, y);
        }).ToArray();

        var connectors = Connectors.Select(connector =>
        {
            var (fromX, fromY) = Rotate(connector.FromOffsetX, connector.FromOffsetY);
            var (toX, toY) = Rotate(connector.ToOffsetX, connector.ToOffsetY);
            return new BlueprintConnector(
                fromX, fromY, NextSide(connector.FromSide),
                toX, toY, NextSide(connector.ToSide),
                connector.Cells.Select(cell => Rotate(cell.X, cell.Y)).ToArray(),
                connector.OutputIndex);
        }).ToArray();

        return new Blueprint(Name, components, connectors, SavedAt);
    }

    private static PortSide NextSide(PortSide side) =>
        (PortSide)(((int)side + 1) % 4); // Top → Right → Bottom → Left → Top.

    private static PortSide OutputSideOf((int Top, int Right, int Bottom, int Left) outputs) =>
        outputs.Right > 0 ? PortSide.Right
        : outputs.Bottom > 0 ? PortSide.Bottom
        : outputs.Left > 0 ? PortSide.Left
        : PortSide.Top;
}
