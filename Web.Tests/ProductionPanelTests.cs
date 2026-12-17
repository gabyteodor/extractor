// File: ProductionPanelTests.cs
// Purpose: Verifies live matter rendering and shared grid selection in the production inspector.
// Part of: Elemental Synthesis - Game Specification

using ElementalSynthesis.Application.Services;
using ElementalSynthesis.Web.Components;
using MediatR;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using NUnit.Framework;

namespace ElementalSynthesis.Web.Tests;

[TestFixture]
public class ProductionPanelTests
{
    [Test]
    public async Task ProductionPanel_ContainerWithProducedAtom_RendersStoredAtom()
    {
        var state = new GameStateService(includeStarterNetwork: true);
        state.Advance(2);

        var html = await RenderPanel(state);

        Assert.That(html, Does.Contain("1 / 50 items"));
        Assert.That(html, Does.Contain("1[1,0,0,0]"));
        Assert.That(html, Does.Contain("Compound with 1 atom and 0 bonds."));
    }

    [Test]
    public async Task ProductionPanel_SharedGridPosition_RendersSelectedProducer()
    {
        var state = new GameStateService(includeStarterNetwork: true);

        var html = await RenderPanel(state, (0, 0));

        Assert.That(html, Does.Contain("Electrons / atom"));
        Assert.That(html, Does.Contain("value=\"0:0\""));
        Assert.That(html, Does.Contain("Atom Producer (0, 0)"));
        Assert.That(html, Does.Not.Contain("/ 50 items"));
    }

    private static async Task<string> RenderPanel(GameStateService state, (int X, int Y)? selectedPosition = null)
    {
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddSingleton(state);
        services.AddMediatR(configuration => configuration.RegisterServicesFromAssembly(typeof(GameStateService).Assembly));
        await using var provider = services.BuildServiceProvider();
        await using var renderer = new HtmlRenderer(provider, provider.GetRequiredService<ILoggerFactory>());

        return await renderer.Dispatcher.InvokeAsync(async () =>
        {
            var parameters = selectedPosition is null
                ? ParameterView.Empty
                : ParameterView.FromDictionary(new Dictionary<string, object?>
                {
                    [nameof(ProductionPanel.SelectedPosition)] = selectedPosition
                });
            var output = await renderer.RenderComponentAsync<ProductionPanel>(parameters);
            return output.ToHtmlString();
        });
    }
}
