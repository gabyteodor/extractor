// File: InventoryPageTests.cs
// Purpose: Verifies inventory slots, stored matter, values, and actions render correctly.
// Part of: Elemental Synthesis - Game Specification

using ElementalSynthesis.Application.Services;
using ElementalSynthesis.Core;
using ElementalSynthesis.Web.Services;
using MediatR;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Routing;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.JSInterop;
using System.Reflection;
using InventoryPage = ElementalSynthesis.Web.Pages.Inventory;

namespace ElementalSynthesis.Web.Tests;

[TestFixture]
public class InventoryPageTests
{
    [Test]
    public async Task InventoryPage_FullContainer_RendersContentsValueAndActions()
    {
        var state = new GameStateService();
        var container = new MatterContainer((3, 4), capacity: 2);
        container.TryAdd(new Compound(new Atom(4, 0, 0, 0, 5)));
        container.TryAdd(new Compound(new Atom(4, 0, 0, 0, 5)));
        state.Inventory.AddComponent(container);

        var html = await RenderPage(state);

        Assert.Multiple(() =>
        {
            Assert.That(html, Does.Contain(">Inventory</h1>"));
            Assert.That(html, Does.Contain("1 / 10"));
            Assert.That(html, Does.Contain("2 / 2 items"));
            Assert.That(html, Does.Contain("5[4,0,0,0]"));
            Assert.That(html, Does.Contain("× 2"));
            Assert.That(html, Does.Contain("Contents value"));
            Assert.That(html, Does.Contain("40 money"));
            Assert.That(html, Does.Contain("Restore to grid"));
            Assert.That(html, Does.Contain("Sell for 40"));
            Assert.That(html, Does.Contain("Full"));
        });
    }

    [Test]
    public async Task InventoryPage_UnsaturatedAtoms_RendersNonzeroSaleValue()
    {
        var state = new GameStateService();
        var container = new MatterContainer((3, 4), capacity: 2);
        container.TryAdd(new Compound(new Atom(1, 0, 0, 0, 1)));
        container.TryAdd(new Compound(new Atom(1, 0, 0, 0, 1)));
        state.Inventory.AddComponent(container);

        var html = await RenderPage(state);

        Assert.That(html, Does.Contain("1[1,0,0,0]"));
        Assert.That(html, Does.Contain("2 money"));
        Assert.That(html, Does.Contain("Sell for 2"));
        Assert.That(html, Does.Not.Contain("Sell for 0"));
    }

    [Test]
    public async Task InventoryPage_StoredComponent_RendersRestoreAndSellActions()
    {
        var state = new GameStateService();
        state.Inventory.AddComponent(new ElectronEmitter((2, 3)) { PurchasePrice = 1100 });

        var html = await RenderPage(state);

        Assert.Multiple(() =>
        {
            Assert.That(html, Does.Contain("Electron Emitter"));
            Assert.That(html, Does.Contain("Stored component"));
            Assert.That(html, Does.Contain("Restore to grid"));
            Assert.That(html, Does.Contain("Sell for 1100"));
        });
    }

    [Test]
    public async Task InventoryPage_RestoreWhenOriginalCellOccupied_ShowsWarningWithRestoredLocation()
    {
        var state = new GameStateService();
        state.Grid.TryPlace(new ElectronEmitter((2, 3)));
        state.Inventory.AddComponent(new ElectronEmitter((2, 3)));

        var services = new ServiceCollection();
        services.AddLogging();
        services.AddSingleton(state);
        services.AddMediatR(configuration => configuration.RegisterServicesFromAssembly(typeof(GameStateService).Assembly));
        await using var provider = services.BuildServiceProvider();

        var page = new InventoryPage();
        typeof(InventoryPage).GetProperty("GameState", BindingFlags.NonPublic | BindingFlags.Instance)!
            .SetValue(page, state);
        typeof(InventoryPage).GetProperty("Mediator", BindingFlags.NonPublic | BindingFlags.Instance)!
            .SetValue(page, provider.GetRequiredService<IMediator>());

        var restore = typeof(InventoryPage).GetMethod("RestoreComponent", BindingFlags.NonPublic | BindingFlags.Instance)!;
        await (Task)restore.Invoke(page, new object[] { 0 })!;

        var warning = typeof(InventoryPage).GetField("operationWarning", BindingFlags.NonPublic | BindingFlags.Instance)!
            .GetValue(page);
        var result = typeof(InventoryPage).GetField("operationResult", BindingFlags.NonPublic | BindingFlags.Instance)!
            .GetValue(page) as string;

        Assert.Multiple(() =>
        {
            Assert.That(warning, Is.True);
            Assert.That(result, Does.Contain("Warning"));
            Assert.That(result, Does.Contain("(2, 3)"));
            Assert.That(result, Does.Contain("(0, 0)"));
        });
    }

    [Test]
    public async Task InventoryPage_EmptyInventory_RendersAllTenEmptySlots()
    {
        var state = new GameStateService();

        var html = await RenderPage(state);

        Assert.Multiple(() =>
        {
            Assert.That(html, Does.Contain("0 / 10"));
            Assert.That(html, Does.Contain("Slot 10"));
            Assert.That(CountOccurrences(html, "Empty slot"), Is.EqualTo(10));
        });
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
        services.AddSingleton<IJSRuntime>(new NoopJsRuntime());
        services.AddSingleton(new GameSettings());
        services.AddSingleton<NavigationManager>(new TestNavigationManager());
        services.AddMediatR(configuration => configuration.RegisterServicesFromAssembly(typeof(GameStateService).Assembly));
        await using var provider = services.BuildServiceProvider();
        await using var renderer = new HtmlRenderer(provider, provider.GetRequiredService<ILoggerFactory>());

        return await renderer.Dispatcher.InvokeAsync(async () =>
        {
            var output = await renderer.RenderComponentAsync<InventoryPage>(ParameterView.Empty);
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
