// File: AtlasPageTests.cs
// Purpose: Verifies the atlas map renders its viewport, states and details panel.
// Part of: Elemental Synthesis - Game Specification

using ElementalSynthesis.Application.Services;
using MediatR;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using AtlasPage = ElementalSynthesis.Web.Pages.Atlas;

namespace ElementalSynthesis.Web.Tests;

[TestFixture]
public class AtlasPageTests
{
    [Test]
    public async Task AtlasPage_FreshGame_RendersOriginRevealedDiamondAndLegend()
    {
        var state = new GameStateService { Money = 1000 };

        var html = await RenderPage(state);

        Assert.Multiple(() =>
        {
            Assert.That(html, Does.Contain(">Atlas</h1>"));
            Assert.That(html, Does.Contain("Money:"));
            Assert.That(html, Does.Contain("Explored:"));
            Assert.That(html, Does.Contain("★"));
            Assert.That(html, Does.Contain("Select a node on the map to inspect it."));
            Assert.That(html, Does.Contain("Mythic"));
            Assert.That(html, Does.Contain("Uncharted"));

            // The 11x11 viewport shows the whole initial diamond: 40 revealed + origin.
            Assert.That(CountOccurrences(html, "atlas-cell revealed"), Is.EqualTo(40));
            Assert.That(CountOccurrences(html, "atlas-cell hidden"), Is.EqualTo(80));
        });
    }

    [Test]
    public async Task AtlasPage_ExploredNeighbor_RendersExploredMark()
    {
        var state = new GameStateService { Money = 1000 };
        state.TryExploreAtlasNode((1, 0), out _, out _, out _);

        var html = await RenderPage(state);

        Assert.That(html, Does.Contain("✓"));
        Assert.That(html, Does.Contain("Explored:").And.Contain("2"));
    }

    [Test]
    public async Task AtlasPage_MultiplesOfFive_RenderFixedRarity()
    {
        var state = new GameStateService { Money = 100000 };
        // Ring out to (5, 0) so the fixed Rare node enters the revealed area.
        state.TryExploreAtlasNode((1, 0), out _, out _, out _);
        state.TryExploreAtlasNode((2, 0), out _, out _, out _);
        state.TryExploreAtlasNode((3, 0), out _, out _, out _);
        state.TryExploreAtlasNode((4, 0), out _, out _, out _);
        state.TryExploreAtlasNode((5, 0), out _, out _, out _);

        var html = await RenderPage(state);

        Assert.That(CountOccurrences(html, "rarity-rare"), Is.GreaterThan(0));
    }

    private static int CountOccurrences(string text, string value)
    {
        var count = 0;
        for (var index = text.IndexOf(value, StringComparison.Ordinal);
             index >= 0;
             index = text.IndexOf(value, index + value.Length, StringComparison.Ordinal))
            count++;
        return count;
    }

    private static async Task<string> RenderPage(GameStateService state)
    {
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddSingleton(state);
        services.AddSingleton<NavigationManager>(new TestNavigationManager());
        services.AddMediatR(configuration => configuration.RegisterServicesFromAssembly(typeof(GameStateService).Assembly));
        await using var provider = services.BuildServiceProvider();
        await using var renderer = new HtmlRenderer(provider, provider.GetRequiredService<ILoggerFactory>());

        return await renderer.Dispatcher.InvokeAsync(async () =>
        {
            var output = await renderer.RenderComponentAsync<AtlasPage>(ParameterView.Empty);
            return output.ToHtmlString();
        });
    }

    private sealed class TestNavigationManager : NavigationManager
    {
        public TestNavigationManager() => Initialize("http://localhost/", "http://localhost/");

        protected override void NavigateToCore(string uri, bool forceLoad)
        {
        }
    }
}
