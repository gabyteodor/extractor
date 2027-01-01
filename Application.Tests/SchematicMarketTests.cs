// File: SchematicMarketTests.cs
// Purpose: Unit tests for shared market listings, purchases and persistence.
// Spec: Section 10.4 - Market flow
// Part of: Elemental Synthesis - Game Specification

using System;
using System.IO;
using NUnit.Framework;
using ElementalSynthesis.Application.Services;
using ElementalSynthesis.Core;

namespace ElementalSynthesis.Application.Tests;

[TestFixture]
public class SchematicMarketTests
{
    private string _path = string.Empty;

    [SetUp]
    public void SetUp() =>
        _path = Path.Combine(Path.GetTempPath(), $"elemental-market-{Guid.NewGuid():N}.json");

    [TearDown]
    public void TearDown()
    {
        if (File.Exists(_path)) File.Delete(_path);
    }

    private static Schematic Sample(string name = "Sample", string seller = "seller-1", double price = 250) =>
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
    public void TryList_NewListing_IsVisibleToEveryone()
    {
        var market = new SchematicMarket();
        var listing = Sample();

        var listed = market.TryList(listing, out var error);

        Assert.That(listed, Is.True, error);
        Assert.That(market.Listings, Has.Count.EqualTo(1));
        Assert.That(market.Find(listing.Id), Is.SameAs(listing));
    }

    [Test]
    public void TryList_DuplicateNameIgnoringCase_Rejects()
    {
        var market = new SchematicMarket();
        Assert.That(market.TryList(Sample("Line"), out _), Is.True);

        var listed = market.TryList(Sample("line"), out var error);

        Assert.That(listed, Is.False);
        Assert.That(error, Does.Contain("already listed"));
        Assert.That(market.Listings, Has.Count.EqualTo(1));
    }

    [Test]
    public void TryPurchase_OwnListing_Rejects()
    {
        var market = new SchematicMarket();
        var listing = Sample(seller: "seller-1");
        Assert.That(market.TryList(listing, out _), Is.True);

        var bought = market.TryPurchase(listing.Id, "seller-1", out _, out _, out var error);

        Assert.That(bought, Is.False);
        Assert.That(error, Is.EqualTo("You cannot buy your own listing."));
    }

    [Test]
    public void TryPurchase_OtherBuyer_ReturnsListingWithoutRemovingIt()
    {
        var market = new SchematicMarket();
        var listing = Sample(price: 325);
        Assert.That(market.TryList(listing, out _), Is.True);

        var bought = market.TryPurchase(listing.Id, "buyer-1", out var found, out var price, out var error);

        Assert.That(bought, Is.True, error);
        Assert.That(found!.Id, Is.EqualTo(listing.Id));
        Assert.That(price, Is.EqualTo(325));
        Assert.That(market.Listings, Has.Count.EqualTo(1));
    }

    [Test]
    public void TryDelist_OnlySellerCanRemoveListing()
    {
        var market = new SchematicMarket();
        var listing = Sample(seller: "seller-1");
        Assert.That(market.TryList(listing, out _), Is.True);

        Assert.That(market.TryDelist(listing.Id, "buyer-1", out var wrongSellerError), Is.False);
        Assert.That(wrongSellerError, Does.Contain("Only the seller"));
        Assert.That(market.Listings, Has.Count.EqualTo(1));

        Assert.That(market.TryDelist(listing.Id, "seller-1", out var error), Is.True, error);
        Assert.That(market.Listings, Is.Empty);
    }

    [Test]
    public void Market_PersistsListingsAndPendingEarningsAndClaimsOnce()
    {
        var market = new SchematicMarket(_path);
        var listing = Sample(price: 250);
        Assert.That(market.TryList(listing, out var error), Is.True, error);
        market.RecordSale("seller-1", 250);

        var reloaded = new SchematicMarket(_path);
        Assert.That(reloaded.Listings, Has.Count.EqualTo(1));
        Assert.That(reloaded.GetPendingEarnings("seller-1"), Is.EqualTo(250));

        var claimed = reloaded.ClaimEarnings("seller-1");

        Assert.That(claimed, Is.EqualTo(250));
        Assert.That(reloaded.GetPendingEarnings("seller-1"), Is.Zero);
        Assert.That(new SchematicMarket(_path).GetPendingEarnings("seller-1"), Is.Zero);
    }

    [Test]
    public void Market_UnwritablePath_RejectsListingAndKeepsNothing()
    {
        var blockingFile = Path.Combine(Path.GetTempPath(), $"elemental-blocking-{Guid.NewGuid():N}");
        File.WriteAllText(blockingFile, "not a directory");
        try
        {
            var market = new SchematicMarket(Path.Combine(blockingFile, "market.json"));

            var listed = market.TryList(Sample(), out var error);

            Assert.That(listed, Is.False);
            Assert.That(error, Does.Contain("disk"));
            Assert.That(market.Listings, Is.Empty);
        }
        finally
        {
            File.Delete(blockingFile);
        }
    }
}
