// File: ToolboxTests.cs
// Purpose: Verifies toolbox rendering and collapse behavior.
// Part of: Elemental Synthesis - Game Specification

using ElementalSynthesis.Application.Services;
using ElementalSynthesis.Web.Components;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using NUnit.Framework;

namespace ElementalSynthesis.Web.Tests;

[TestFixture]
public class ToolboxTests
{
    [Test]
    public async Task Toolbox_Expanded_RendersCollapseToggleAndCategories()
    {
        var state = new GameStateService();

        var html = await RenderToolbox(state, collapsed: false);

        Assert.Multiple(() =>
        {
            Assert.That(html, Does.Contain("aria-expanded=\"true\""));
            Assert.That(html, Does.Contain("Collapse tools panel"));
            Assert.That(html, Does.Contain("Blueprints"));
            Assert.That(html, Does.Contain("Select a component to build"));
        });
    }

    [Test]
    public async Task Toolbox_Collapsed_RendersHeaderOnly()
    {
        var state = new GameStateService();

        var html = await RenderToolbox(state, collapsed: true);

        Assert.Multiple(() =>
        {
            Assert.That(html, Does.Contain("toolbox collapsed"));
            Assert.That(html, Does.Contain("aria-expanded=\"false\""));
            Assert.That(html, Does.Contain("Expand tools panel"));
            Assert.That(html, Does.Contain(">Toolbox</button>"));
            Assert.That(html, Does.Contain("panel-title-button"));
            Assert.That(html, Does.Not.Contain("Blueprints"));
            Assert.That(html, Does.Not.Contain("Select a component to build"));
        });
    }

    [Test]
    public async Task Toolbox_ToggleCollapsed_RaisesChangedCallback()
    {
        var toolbox = new Toolbox();
        bool? raised = null;
        typeof(Toolbox)
            .GetProperty(nameof(Toolbox.CollapsedChanged))!
            .SetValue(toolbox, EventCallback.Factory.Create<bool>(new object(), value => raised = value));

        await (Task)typeof(Toolbox)
            .GetMethod("ToggleCollapsedAsync", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)!
            .Invoke(toolbox, null)!;

        Assert.That(raised, Is.True);
    }

    private static async Task<string> RenderToolbox(GameStateService state, bool collapsed)
    {
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddSingleton(state);
        services.AddSingleton(new BlueprintLibrary());
        await using var provider = services.BuildServiceProvider();
        await using var renderer = new HtmlRenderer(provider, provider.GetRequiredService<ILoggerFactory>());

        return await renderer.Dispatcher.InvokeAsync(async () =>
        {
            var parameters = ParameterView.FromDictionary(new Dictionary<string, object?>
            {
                [nameof(Toolbox.Collapsed)] = collapsed
            });
            var output = await renderer.RenderComponentAsync<Toolbox>(parameters);
            return output.ToHtmlString();
        });
    }
}
