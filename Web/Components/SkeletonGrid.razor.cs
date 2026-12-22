// File: SkeletonGrid.razor.cs
// Purpose: Grid geometry for drawing Compound Shape Filter skeletons.
// Part of: Elemental Synthesis - Game Specification

using ElementalSynthesis.Core;
using Microsoft.AspNetCore.Components;

namespace ElementalSynthesis.Web.Components;

public partial class SkeletonGrid
{
    /// <summary>
    /// Gets or sets the number of atom rows/columns shown in the viewport.
    /// </summary>
    [Parameter]
    public int Size { get; set; } = 6;

    /// <summary>
    /// Gets or sets the X coordinate rendered in the leftmost atom column.
    /// </summary>
    [Parameter]
    public int OriginX { get; set; }

    /// <summary>
    /// Gets or sets the Y coordinate rendered in the bottom atom row.
    /// </summary>
    [Parameter]
    public int OriginY { get; set; }

    /// <summary>
    /// Gets or sets the drawn skeleton links.
    /// </summary>
    [Parameter]
    public IReadOnlyList<ShapeLink> Links { get; set; } = Array.Empty<ShapeLink>();

    /// <summary>
    /// Raised when a line is clicked, with its two endpoint positions.
    /// </summary>
    [Parameter]
    public EventCallback<((int X, int Y) From, (int X, int Y) To)> LinkToggled { get; set; }

    private ShapeLink? FindLink((int X, int Y) from, (int X, int Y) to) =>
        Links.FirstOrDefault(link => link.Connects(from, to));

    private Task Toggle((int X, int Y) from, (int X, int Y) to) =>
        LinkToggled.InvokeAsync((from, to));
}
