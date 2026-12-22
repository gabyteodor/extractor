// File: CompoundShapeEditor.razor.cs
// Purpose: Drawing logic for the Compound Shape Filter skeleton editor.
// Part of: Elemental Synthesis - Game Specification

using ElementalSynthesis.Core;
using Microsoft.AspNetCore.Components;

namespace ElementalSynthesis.Web.Components;

public partial class CompoundShapeEditor
{
    /// <summary>
    /// Configuration emitted whenever the match mode or the drawn links change.
    /// </summary>
    public sealed record ShapeConfiguration(string MatchMode, IReadOnlyList<ShapeLink> Links);

    /// <summary>
    /// Number of atom rows/columns in the expanded drawing viewport. The canvas is
    /// unbounded: panning moves the origin, and only drawn links matter.
    /// </summary>
    public const int PopupViewSize = 10;

    private bool _popupOpen;
    private (int X, int Y) _popupOrigin;

    /// <summary>
    /// Gets or sets the match mode shown in the editor (exact or contains).
    /// </summary>
    [Parameter]
    public string MatchMode { get; set; } = CompoundShapeFilter.ExactMode;

    /// <summary>
    /// Gets or sets the skeleton links currently drawn.
    /// </summary>
    [Parameter]
    public IReadOnlyList<ShapeLink> Links { get; set; } = Array.Empty<ShapeLink>();

    /// <summary>
    /// Raised with the full configuration after every edit.
    /// </summary>
    [Parameter]
    public EventCallback<ShapeConfiguration> ConfigurationChanged { get; set; }

    /// <summary>
    /// Gets or sets the minimum number of atom rows/columns in the preview grid.
    /// </summary>
    [Parameter]
    public int Size { get; set; } = 6;

    /// <summary>
    /// Gets or sets the maximum number of atom rows/columns in the preview grid.
    /// </summary>
    [Parameter]
    public int MaximumPreviewSize { get; set; } = 8;

    private (int X, int Y) PreviewOrigin
    {
        get
        {
            if (Links.Count == 0) return (0, 0);
            // The origin (0,0) is always kept inside the preview window.
            return (Math.Min(0, Links.Min(link => Math.Min(link.From.X, link.To.X))),
                    Math.Min(0, Links.Min(link => Math.Min(link.From.Y, link.To.Y))));
        }
    }

    private int PreviewSize
    {
        get
        {
            if (Links.Count == 0) return Size;
            var origin = PreviewOrigin;
            var maxX = Math.Max(0, Links.Max(link => Math.Max(link.From.X, link.To.X)));
            var maxY = Math.Max(0, Links.Max(link => Math.Max(link.From.Y, link.To.Y)));
            var extent = Math.Max(maxX - origin.X + 1, maxY - origin.Y + 1);
            return Math.Clamp(extent, Size, Math.Max(Size, MaximumPreviewSize));
        }
    }

    private void OpenPopup()
    {
        _popupOrigin = CenteredOrigin();
        _popupOpen = true;
    }

    private void ClosePopup() => _popupOpen = false;

    private void Pan(int deltaX, int deltaY) =>
        _popupOrigin = ClampOrigin((_popupOrigin.X + deltaX, _popupOrigin.Y + deltaY));

    /// <summary>
    /// Keeps the origin (0,0) inside the popup viewport so it is always visible.
    /// </summary>
    private static (int X, int Y) ClampOrigin((int X, int Y) origin) =>
        (Math.Clamp(origin.X, -(PopupViewSize - 1), 0),
         Math.Clamp(origin.Y, -(PopupViewSize - 1), 0));

    private void FitView() => _popupOrigin = CenteredOrigin();

    private (int X, int Y) CenteredOrigin()
    {
        if (Links.Count == 0) return (0, 0);

        var minX = Links.Min(link => Math.Min(link.From.X, link.To.X));
        var minY = Links.Min(link => Math.Min(link.From.Y, link.To.Y));
        var maxX = Links.Max(link => Math.Max(link.From.X, link.To.X));
        var maxY = Links.Max(link => Math.Max(link.From.Y, link.To.Y));

        return ClampOrigin((
            minX - (PopupViewSize - (maxX - minX + 1)) / 2,
            minY - (PopupViewSize - (maxY - minY + 1)) / 2));
    }

    private async Task ToggleLink(((int X, int Y) From, (int X, int Y) To) endpoints)
    {
        var links = CloneLinks();
        var existing = links.FirstOrDefault(link => link.Connects(endpoints.From, endpoints.To));
        if (existing is not null)
            links.Remove(existing);
        else
            links.Add(new ShapeLink(endpoints.From, endpoints.To));

        await Emit(links);
    }

    private async Task SetStrength((ShapeLink Link, int Strength) change)
    {
        var links = CloneLinks();
        var target = links.FirstOrDefault(link => link.Connects(change.Link.From, change.Link.To));
        if (target is null) return;

        target.Strength = Math.Clamp(change.Strength, ShapeLink.AnyStrength, ShapeLink.MaximumStrength);
        await Emit(links);
    }

    private async Task SetMatchMode(ChangeEventArgs args)
    {
        var mode = string.Equals(args.Value?.ToString(), CompoundShapeFilter.ContainsMode, StringComparison.OrdinalIgnoreCase)
            ? CompoundShapeFilter.ContainsMode
            : CompoundShapeFilter.ExactMode;

        await ConfigurationChanged.InvokeAsync(new ShapeConfiguration(mode, CloneLinks()));
    }

    private List<ShapeLink> CloneLinks() =>
        Links.Select(link => new ShapeLink(link.From, link.To, link.Strength)).ToList();

    private Task Emit(IReadOnlyList<ShapeLink> links) =>
        ConfigurationChanged.InvokeAsync(new ShapeConfiguration(MatchMode, links));
}
