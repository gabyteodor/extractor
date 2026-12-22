// File: SkeletonGridTests.cs
// Purpose: Verifies skeleton grid rendering with a panned origin.
// Part of: Elemental Synthesis - Game Specification

using ElementalSynthesis.Core;
using ElementalSynthesis.Web.Components;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using NUnit.Framework;

namespace ElementalSynthesis.Web.Tests;

[TestFixture]
public class SkeletonGridTests
{
    [Test]
    public async Task SkeletonGrid_OriginOffset_UsesAbsoluteCoordinates()
    {
        var html = await RenderGrid(new[] { new ShapeLink((2, 3), (3, 3)) }, originX: 2, originY: 3, size: 4);

        Assert.That(html, Does.Contain("title=\"Link (2,3)-(3,3)\""));
        Assert.That(html, Does.Contain("shape-edge drawn"));
    }

    [Test]
    public async Task SkeletonGrid_OriginNode_IsHighlighted()
    {
        var html = await RenderGrid(Array.Empty<ShapeLink>(), originX: 0, originY: 0, size: 4);

        Assert.That(html, Does.Contain("shape-node origin"));
        Assert.That(html, Does.Contain("title=\"Origin (0,0)\""));
    }

    [Test]
    public async Task SkeletonGrid_OriginOffset_DrawsVerticalEdge()
    {
        var html = await RenderGrid(new[] { new ShapeLink((2, 3), (2, 4)) }, originX: 2, originY: 3, size: 4);

        Assert.That(html, Does.Contain("title=\"Link (2,3)-(2,4)\""));
        Assert.That(html, Does.Contain("shape-edge vertical drawn"));
    }

    private static async Task<string> RenderGrid(IReadOnlyList<ShapeLink> links, int originX, int originY, int size)
    {
        var services = new ServiceCollection();
        services.AddLogging();
        await using var provider = services.BuildServiceProvider();
        await using var renderer = new HtmlRenderer(provider, provider.GetRequiredService<ILoggerFactory>());

        return await renderer.Dispatcher.InvokeAsync(async () =>
        {
            var parameters = ParameterView.FromDictionary(new Dictionary<string, object?>
            {
                [nameof(SkeletonGrid.Links)] = links,
                [nameof(SkeletonGrid.OriginX)] = originX,
                [nameof(SkeletonGrid.OriginY)] = originY,
                [nameof(SkeletonGrid.Size)] = size
            });
            var output = await renderer.RenderComponentAsync<SkeletonGrid>(parameters);
            return output.ToHtmlString();
        });
    }
}
