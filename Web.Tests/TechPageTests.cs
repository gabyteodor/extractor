// File: TechPageTests.cs
// Purpose: Verifies tech upgrades and their costs are visible on the Tech Tree page.
// Part of: Elemental Synthesis - Game Specification

using System.Reflection;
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
    public async Task TechPage_MoneyOnly_DoesNotShowTechPointsOrResearchAtoms()
    {
        var html = await RenderTechPage(new GameStateService { Money = 1000, Atoms = 100 });

        Assert.Multiple(() =>
        {
            Assert.That(html, Does.Not.Contain("tech points").IgnoreCase);
            Assert.That(html, Does.Not.Contain("research atoms").IgnoreCase);
            Assert.That(html, Does.Not.Contain("Remaining:").IgnoreCase);
        });
    }

    [Test]
    public async Task TechPage_PurchaseNode_ShowsMoneyOnlyResult()
    {
        var state = new GameStateService { Money = 1000, Atoms = 100 };
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddSingleton(state);
        services.AddMediatR(configuration =>
            configuration.RegisterServicesFromAssembly(typeof(GameStateService).Assembly));
        await using var provider = services.BuildServiceProvider();

        var page = new TechPage();
        typeof(TechPage).GetProperty("GameState", BindingFlags.NonPublic | BindingFlags.Instance)!
            .SetValue(page, state);
        typeof(TechPage).GetProperty("Mediator", BindingFlags.NonPublic | BindingFlags.Instance)!
            .SetValue(page, provider.GetRequiredService<IMediator>());
        var purchase = typeof(TechPage).GetMethod("PurchaseNode", BindingFlags.NonPublic | BindingFlags.Instance)!;

        await (Task)purchase.Invoke(page, new object[] { "ee_unlock" })!;

        var result = typeof(TechPage)
            .GetField("purchaseResult", BindingFlags.NonPublic | BindingFlags.Instance)!
            .GetValue(page) as string;

        Assert.Multiple(() =>
        {
            Assert.That(result, Is.EqualTo("Purchased Electron Emitter Unlock! Remaining: 950 money"));
            Assert.That(result, Does.Not.Contain("atom"));
        });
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
