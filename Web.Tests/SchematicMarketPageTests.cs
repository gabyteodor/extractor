// File: SchematicMarketPageTests.cs
// Purpose: Verifies the Schematix market page renders listings and owned schematics.
// Spec: Section 10 - Schematix feature
// Part of: Elemental Synthesis - Game Specification

using ElementalSynthesis.Application.Services;
using ElementalSynthesis.Core;
using ElementalSynthesis.Web.Services;
using MediatR;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using NUnit.Framework;
using MarketPage = ElementalSynthesis.Web.Pages.Market;

namespace ElementalSynthesis.Web.Tests;

[TestFixture]
public class SchematicMarketPageTests
{
    private static Schematic Sample(string name = "Atom line", string seller = "seller-1", double price = 250) =>
        new(
            name,
            new[]
            {
                new BlueprintComponent(new ElectronEmitter((0, 0)), 0, 0),
                new BlueprintComponent(new AtomProducer((0, 0)), 1, 0)
            },
            new[]
            {
                new BlueprintConnector(0, 0, PortSide.Right, 1, 0, PortSide.Left)
            },
            seller,
            price);

    [Test]
    public async Task MarketPage_EmptyMarket_ShowsEmptyStatesAndInstructions()
    {
        var html = await RenderMarket(new GameStateService(), new SchematicMarket(), "buyer-1");

        Assert.Multiple(() =>
        {
            Assert.That(html, Does.Contain("Schematix Market"));
            Assert.That(html, Does.Contain("No schematics are listed yet."));
            Assert.That(html, Does.Contain("You do not own any schematics yet."));
            Assert.That(html, Does.Contain("Create Schematic"));
        });
    }

    [Test]
    public async Task MarketPage_OtherSellerListing_ShowsBuyButtonAndDerivedFacts()
    {
        var market = new SchematicMarket();
        Assert.That(market.TryList(Sample(price: 325), out _), Is.True);
        var state = new GameStateService { Money = 1000 };
        state.TechTree.GetNode(TechTree.SchematixId)!.IsPurchased = true;

        var html = await RenderMarket(state, market, "buyer-1");

        Assert.Multiple(() =>
        {
            Assert.That(html, Does.Contain("Atom line"));
            Assert.That(html, Does.Contain("Buy for 325"));
            Assert.That(html, Does.Contain("1x EE, 1x AP"));
            Assert.That(html, Does.Contain("Component cost per use"));
            Assert.That(html, Does.Contain("None (self-contained)"));
            Assert.That(html, Does.Not.Contain("You cannot buy your own listing"));
        });
    }

    [Test]
    public async Task MarketPage_OwnListing_ShowsDelistInsteadOfBuy()
    {
        var market = new SchematicMarket();
        var listing = Sample(seller: "buyer-1");
        Assert.That(market.TryList(listing, out _), Is.True);
        var state = new GameStateService { Money = 1000 };
        state.TechTree.GetNode(TechTree.SchematixId)!.IsPurchased = true;

        var html = await RenderMarket(state, market, "buyer-1");

        Assert.That(html, Does.Contain("Your listing"));
        Assert.That(html, Does.Contain("Delist"));
        Assert.That(html, Does.Not.Contain("Buy for"));
    }

    [Test]
    public async Task MarketPage_OwnedSchematic_ShowsUnlimitedUseButton()
    {
        var market = new SchematicMarket();
        var state = new GameStateService { Money = 10_000 };
        state.TechTree.GetNode(TechTree.SchematixId)!.IsPurchased = true;
        Assert.That(state.TryPurchaseSchematic(Sample(seller: "seller-1", price: 100), out _), Is.True);

        var html = await RenderMarket(state, market, "buyer-1");

        Assert.That(html, Does.Contain("Owned schematics"));
        Assert.That(html, Does.Contain("Unlimited uses"));
        Assert.That(html, Does.Contain("Use schematic"));
        Assert.That(html, Does.Contain("Component cost per use"));
    }

    [Test]
    public async Task MarketPage_LockedTech_ShowsUnlockNotice()
    {
        var html = await RenderMarket(new GameStateService(), new SchematicMarket(), "buyer-1");

        Assert.That(html, Does.Contain("Schematix is locked"));
        Assert.That(html, Does.Contain("Tech Tree"));
    }

    private static async Task<string> RenderMarket(
        GameStateService state,
        SchematicMarket market,
        string userId)
    {
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddSingleton(state);
        services.AddSingleton(market);
        var player = new PlayerContext(
            new FakeAuthenticationStateProvider(FakeAuthenticationStateProvider.CreateUser(userId)),
            new HttpContextAccessor());
        services.AddSingleton(player);
        services.AddSingleton<NavigationManager>(new TestNavigationManager());
        services.AddMediatR(configuration =>
            configuration.RegisterServicesFromAssembly(typeof(GameStateService).Assembly));
        await using var provider = services.BuildServiceProvider();
        await using var renderer = new HtmlRenderer(provider, provider.GetRequiredService<ILoggerFactory>());

        return await renderer.Dispatcher.InvokeAsync(async () =>
        {
            var output = await renderer.RenderComponentAsync<MarketPage>(ParameterView.Empty);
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
