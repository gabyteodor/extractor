// File: TechPageTests.cs
// Purpose: Verifies tech upgrades and their costs are visible on the Tech Tree page.
// Part of: Elemental Synthesis - Game Specification

using ElementalSynthesis.Application.Services;
using ElementalSynthesis.Core;
using MediatR;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using TechPage = ElementalSynthesis.Web.Pages.Tech;

namespace ElementalSynthesis.Web.Tests;

[TestFixture]
public class TechPageTests
{
    [Test]
    public async Task TechPage_EfficientHandling_RendersAsFreeAvailableUpgrade()
    {
        var html = await RenderTechPage(new GameStateService());

        Assert.That(html, Does.Contain("Efficient Handling - Free"));
        Assert.That(html, Does.Contain("replaces it with an empty container"));
        Assert.That(html, Does.Contain("preserving capacity, rotation, and connections"));
    }

    [Test]
    public async Task TechPage_PurchasedRepeatableNode_RemainsBuyable()
    {
        var state = new GameStateService();
        var node = state.TechTree.GetNode("ef_time_reduction")!;
        node.IsPurchased = true;
        node.CurrentLevel = 1;

        var html = await RenderTechPage(state);

        Assert.That(html, Does.Contain("EF Time Reduction [Level 1] → Level 2"));
        Assert.That(html, Does.Contain("100 money"));
        // It must look upgradeable, not like a completed node.
        Assert.That(html, Does.Contain("tech-node upgradeable"));
        Assert.That(html, Does.Not.Contain("tech-node purchased"));
    }

    [Test]
    public async Task TechPage_DevelopmentEnvironment_ShowsPlayergodButton()
    {
        var html = await RenderTechPage(new GameStateService(), "Development");

        Assert.That(html, Does.Contain("Playergod - upgrade all research"));
    }

    [Test]
    public async Task TechPage_ProductionEnvironment_HidesPlayergodButton()
    {
        var html = await RenderTechPage(new GameStateService(), "Production");

        Assert.That(html, Does.Not.Contain("Playergod"));
    }

    private static async Task<string> RenderTechPage(GameStateService state, string environmentName = "Development")
    {
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddSingleton(state);
        services.AddSingleton<IWebHostEnvironment>(new FakeWebHostEnvironment(environmentName));
        services.AddMediatR(configuration => configuration.RegisterServicesFromAssembly(typeof(GameStateService).Assembly));
        await using var provider = services.BuildServiceProvider();
        await using var renderer = new HtmlRenderer(provider, provider.GetRequiredService<ILoggerFactory>());

        return await renderer.Dispatcher.InvokeAsync(async () =>
        {
            var output = await renderer.RenderComponentAsync<TechPage>(ParameterView.Empty);
            return output.ToHtmlString();
        });
    }
}
