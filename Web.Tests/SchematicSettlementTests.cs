// File: SchematicSettlementTests.cs
// Purpose: Verifies pending Schematix seller earnings are credited to sessions.
// Spec: Section 10.4 - Market flow
// Part of: Elemental Synthesis - Game Specification

using ElementalSynthesis.Application.Services;
using ElementalSynthesis.Web.Services;
using Microsoft.Extensions.Logging.Abstractions;
using NUnit.Framework;

namespace ElementalSynthesis.Web.Tests;

[TestFixture]
public class SchematicSettlementTests
{
    [Test]
    public void GetOrCreate_ClaimsPendingMarketEarnings()
    {
        var market = new SchematicMarket();
        var manager = new GameSessionManager(
            new InMemoryGameSaveStore(), new GamePersistenceStatus(), market: market);
        var state = manager.GetOrCreate("seller-1");
        var startingMoney = state.Money;
        market.RecordSale("seller-1", 250);

        var loaded = manager.GetOrCreate("seller-1");

        Assert.That(loaded, Is.SameAs(state));
        Assert.That(loaded.Money, Is.EqualTo(startingMoney + 250));
        Assert.That(market.GetPendingEarnings("seller-1"), Is.Zero);
    }

    [Test]
    public void SaveSession_ClaimsPendingEarningsBeforeWritingSnapshot()
    {
        var store = new InMemoryGameSaveStore();
        var status = new GamePersistenceStatus();
        var market = new SchematicMarket();
        var manager = new GameSessionManager(store, status, market: market);
        var state = manager.GetOrCreate("seller-1");
        var startingMoney = state.Money;
        market.RecordSale("seller-1", 125);
        var service = new GamePersistenceService(
            manager, store, status, NullLogger<GamePersistenceService>.Instance, market);
        var session = manager.Snapshot().Single();

        var saved = service.SaveSession(session);

        Assert.That(saved, Is.True);
        Assert.That(state.Money, Is.EqualTo(startingMoney + 125));
        Assert.That(store.Saves["seller-1"].Money, Is.EqualTo(startingMoney + 125));
    }
}
