// File: PowerUpsPageTests.cs
// Purpose: Verifies the power-ups page, targeting flow and sale bonus preview render.
// Part of: Elemental Synthesis - Game Specification

using System.Reflection;
using ElementalSynthesis.Application.Services;
using ElementalSynthesis.Core;
using ElementalSynthesis.Web.Components;
using ElementalSynthesis.Web.Services;
using MediatR;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.JSInterop;
using NUnit.Framework;
using PowerUpsPage = ElementalSynthesis.Web.Pages.PowerUps;
using InventoryPage = ElementalSynthesis.Web.Pages.Inventory;

namespace ElementalSynthesis.Web.Tests;

[TestFixture]
public class PowerUpsPageTests
{
    [Test]
    public async Task PowerUpsPage_ShowsOwnedAndActivePowerUps()
    {
        var state = new GameStateService();
        state.PowerUps.Owned.Add(new PowerUpItem
        {
            Type = PowerUpType.StableProduction,
            Tier = PowerUpTier.Small,
            Payload = PowerUpPayloads.EncodeStableBlueprint(new Atom(1, 2, 0, 0, 12))
        });
        state.PowerUps.Owned.Add(new PowerUpItem { Type = PowerUpType.Useless, Tier = PowerUpTier.Big });
        Assert.That(state.TryActivatePowerUp(1, out _, out _), Is.True);

        var html = await RenderPage(state);

        Assert.Multiple(() =>
        {
            Assert.That(html, Does.Contain(">Power-ups</h1>"));
            Assert.That(html, Does.Contain("Active effects"));
            Assert.That(html, Does.Contain("Owned power-ups"));
            Assert.That(html, Does.Contain("Useless"));
            Assert.That(html, Does.Contain("Big"));
            Assert.That(html, Does.Contain("Stable Production"));
            Assert.That(html, Does.Contain("Blueprint 12[1,2,0,0]"));
            Assert.That(html, Does.Contain("Select target"));
            Assert.That(html, Does.Contain("4:00"));
        });
    }

    [Test]
    public async Task PowerUpsPage_NoPowerUps_ShowsEmptyStates()
    {
        var state = new GameStateService();

        var html = await RenderPage(state);

        Assert.That(html, Does.Contain("No power-ups are active."));
        Assert.That(html, Does.Contain("Explore the atlas or sell qualifying full containers to find more."));
    }

    [Test]
    public async Task GameGrid_TargetSelectionClick_ActivatesPowerUpOnValidComponent()
    {
        var state = new GameStateService();
        state.Grid.TryPlace(new AtomProducer((1, 2)));
        state.PowerUps.Owned.Add(new PowerUpItem
        {
            Type = PowerUpType.StableProduction,
            Tier = PowerUpTier.Small,
            Payload = PowerUpPayloads.EncodeStableBlueprint(new Atom(1, 0, 0, 0, 7))
        });
        Assert.That(state.TryActivatePowerUp(0, out var requiresTarget, out _), Is.True);
        Assert.That(requiresTarget, Is.True);
        var grid = CreateGrid(state);

        await grid.OnInstanceSelected(true, 1, 2);

        Assert.Multiple(() =>
        {
            Assert.That(state.PendingPowerUpActivation, Is.Null);
            Assert.That(state.PowerUps.Active, Has.Count.EqualTo(1));
            Assert.That(state.PowerUps.Active[0].Target, Is.EqualTo(PowerUpTarget.OnGrid(1, 2)));
        });
    }

    [Test]
    public async Task GameGrid_CancelTargeting_LeavesOwnedItemUnconsumed()
    {
        var state = new GameStateService();
        state.Grid.TryPlace(new AtomProducer((1, 2)));
        state.PowerUps.Owned.Add(new PowerUpItem
        {
            Type = PowerUpType.StableProduction,
            Tier = PowerUpTier.Small,
            Payload = PowerUpPayloads.EncodeStableBlueprint(new Atom(1, 0, 0, 0, 7))
        });
        Assert.That(state.TryActivatePowerUp(0, out _, out _), Is.True);
        var grid = CreateGrid(state);

        await grid.OnCancelSelection();

        Assert.Multiple(() =>
        {
            Assert.That(state.PendingPowerUpActivation, Is.Null);
            Assert.That(state.PowerUps.Owned, Has.Count.EqualTo(1));
            Assert.That(state.PowerUps.Active, Is.Empty);
        });
    }

    [Test]
    public async Task InventoryPage_ActiveSaleBonus_RendersBoostedValueAndSellButton()
    {
        var state = new GameStateService();
        state.PowerUps.Owned.Add(new PowerUpItem { Type = PowerUpType.Useless, Tier = PowerUpTier.Small });
        Assert.That(state.TryActivatePowerUp(0, out _, out _), Is.True);
        var container = new MatterContainer((3, 4), capacity: 2);
        container.TryAdd(new Compound(new Atom(4, 0, 0, 0, 5)));
        container.TryAdd(new Compound(new Atom(4, 0, 0, 0, 5)));
        state.Inventory.AddComponent(container);

        var html = await RenderInventoryPage(state);

        Assert.Multiple(() =>
        {
            Assert.That(html, Does.Contain("Sale bonus:"));
            Assert.That(html, Does.Contain("25%"));
            Assert.That(html, Does.Contain("40 money"));
            Assert.That(html, Does.Contain("50 money with bonus"));
            Assert.That(html, Does.Contain("Sell for 50"));
        });
    }

    private static GameGrid CreateGrid(GameStateService state)
    {
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddSingleton(state);
        services.AddMediatR(config => config.RegisterServicesFromAssembly(typeof(GameStateService).Assembly));
        var provider = services.BuildServiceProvider();

        var grid = new GameGrid();
        typeof(GameGrid).GetProperty("GameState", BindingFlags.NonPublic | BindingFlags.Instance)!
            .SetValue(grid, state);
        typeof(GameGrid).GetProperty("Mediator", BindingFlags.NonPublic | BindingFlags.Instance)!
            .SetValue(grid, provider.GetRequiredService<IMediator>());
        typeof(GameGrid).GetProperty("JS", BindingFlags.NonPublic | BindingFlags.Instance)!
            .SetValue(grid, null);
        return grid;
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
            var output = await renderer.RenderComponentAsync<PowerUpsPage>(ParameterView.Empty);
            return output.ToHtmlString();
        });
    }

    private static async Task<string> RenderInventoryPage(GameStateService state)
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
