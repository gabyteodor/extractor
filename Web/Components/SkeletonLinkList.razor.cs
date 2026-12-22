// File: SkeletonLinkList.razor.cs
// Purpose: Strength-condition editing for drawn skeleton links.
// Part of: Elemental Synthesis - Game Specification

using ElementalSynthesis.Core;
using Microsoft.AspNetCore.Components;

namespace ElementalSynthesis.Web.Components;

public partial class SkeletonLinkList
{
    /// <summary>
    /// Gets or sets the drawn skeleton links.
    /// </summary>
    [Parameter]
    public IReadOnlyList<ShapeLink> Links { get; set; } = Array.Empty<ShapeLink>();

    /// <summary>
    /// Raised when a link's strength condition changes.
    /// </summary>
    [Parameter]
    public EventCallback<(ShapeLink Link, int Strength)> StrengthChanged { get; set; }

    private Task OnStrengthChanged(ShapeLink link, ChangeEventArgs args)
    {
        var strength = int.TryParse(args.Value?.ToString(), out var parsed)
            ? parsed
            : ShapeLink.AnyStrength;
        return StrengthChanged.InvokeAsync((link, strength));
    }
}
