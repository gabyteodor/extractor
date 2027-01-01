// File: CodexPageTests.cs
// Purpose: Verifies the Codex page renders recorded partial matches.
// Part of: Elemental Synthesis - Game Specification

using ElementalSynthesis.Application.Services;
using ElementalSynthesis.Core;
using ElementalSynthesis.Web.Services;
using MediatR;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.JSInterop;
using NUnit.Framework;
using CodexPage = ElementalSynthesis.Web.Pages.Codex;

namespace ElementalSynthesis.Web.Tests;

[TestFixture]
public class CodexPageTests
{
    private static Compound Chain(int length)
    {
        var compound = new Compound("*-*");
        for (var index = 0; index < length; index++)
        {
            var right = index < length - 1 ? 1 : 0;
            var left = index > 0 ? 1 : 0;
            compound.Atoms.Add(new PositionedAtom(new Atom(0, right, 0, left, 1), index, 0));
            if (index > 0)
                compound.Bonds.Add(new CompoundBond((index - 1, 0), (index, 0), 1));
        }
        return compound;
    }

    [Test]
    public async Task CodexPage_NoEntries_ShowsEmptyState()
    {
        var state = new GameStateService();

        var html = await RenderPage(state);

        Assert.Multiple(() =>
        {
            Assert.That(html, Does.Contain(">Codex</h1>"));
            Assert.That(html, Does.Contain("Discovered:"));
            Assert.That(html, Does.Contain(">0</strong>"));
            Assert.That(html, Does.Contain("No partial matches recorded yet"));
        });
    }

    [Test]
    public async Task CodexPage_RecordedPartials_ShowsEntriesAndFoundCount()
    {
        var state = new GameStateService();
        state.Codex.Add(Chain(3));
        state.Codex.Add(Chain(3));
        state.Codex.Add(Chain(4));

        var html = await RenderPage(state);

        Assert.Multiple(() =>
        {
            Assert.That(html, Does.Contain("Discovered:"));
            Assert.That(html, Does.Contain(">2</strong>"));
            Assert.That(html, Does.Contain("3 atoms"));
            Assert.That(html, Does.Contain("2 links"));
            Assert.That(html, Does.Contain("4 atoms"));
            Assert.That(html, Does.Contain("3 links"));
            Assert.That(html, Does.Contain("Found 2"));
            Assert.That(html, Does.Contain("Found 1"));
        });
    }

    private static async Task<string> RenderPage(GameStateService state)
    {
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddSingleton(state);
        services.AddSingleton<IJSRuntime>(new NoopJsRuntime());
        services.AddSingleton(new GameSettings());
        services.AddSingleton<NavigationManager>(new TestNavigationManager());
        services.AddMediatR(configuration =>
            configuration.RegisterServicesFromAssembly(typeof(GameStateService).Assembly));
        await using var provider = services.BuildServiceProvider();
        await using var renderer = new HtmlRenderer(provider, provider.GetRequiredService<ILoggerFactory>());

        return await renderer.Dispatcher.InvokeAsync(async () =>
        {
            var output = await renderer.RenderComponentAsync<CodexPage>(ParameterView.Empty);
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
