// File: ComponentEconomyTests.cs
// Purpose: Unit tests for component purchase costs, payment, selling/refunds and persistence.
// Spec: Section 9 - Money & Economy
// Part of: Elemental Synthesis - Game Specification

using System.Threading;
using NUnit.Framework;
using ElementalSynthesis.Application.Handlers;
using ElementalSynthesis.Application.Services;
using ElementalSynthesis.Core;

namespace ElementalSynthesis.Application.Tests;

[TestFixture]
public class ComponentEconomyTests
{
    [Test]
    public async Task PlaceComponent_StandardTypes_ChargeBasePlusExistingInstanceIncrement()
    {
        var state = new GameStateService(includeStarterNetwork: true)
        {
            Money = 10000
        };
        state.TechTree.MaxOutAllNodes();
        var handler = new PlaceComponentHandler(state);

        // The starter network already owns one EE, CS, AP and CON.
        var first = await handler.Handle(new PlaceComponentCommand("EE", 10, 0), CancellationToken.None);
        var second = await handler.Handle(new PlaceComponentCommand("EE", 11, 0), CancellationToken.None);

        Assert.That(first.Success, Is.True, first.Error);
        Assert.That(first.Cost, Is.EqualTo(1100));
        Assert.That(second.Success, Is.True, second.Error);
        Assert.That(second.Cost, Is.EqualTo(1200));
        Assert.That(state.Money, Is.EqualTo(7700));
        Assert.That(state.Grid.GetAt(10, 0)!.PurchasePrice, Is.EqualTo(1100));
        Assert.That(state.Grid.GetAt(11, 0)!.PurchasePrice, Is.EqualTo(1200));
    }

    [Test]
    public async Task PlaceComponent_OtherTypes_ChargeBasePlusFiveHundredPerInstance()
    {
        var state = new GameStateService { Money = 50000 };
        var handler = new PlaceComponentHandler(state);

        var first = await handler.Handle(new PlaceComponentCommand("ROT", 0, 0), CancellationToken.None);
        var second = await handler.Handle(new PlaceComponentCommand("ROT", 1, 0), CancellationToken.None);

        Assert.That(first.Success, Is.True, first.Error);
        Assert.That(first.Cost, Is.EqualTo(10000));
        Assert.That(second.Success, Is.True, second.Error);
        Assert.That(second.Cost, Is.EqualTo(10500));
        Assert.That(state.Money, Is.EqualTo(29500));
    }

    [Test]
    public async Task PlaceComponent_InsufficientMoney_FailsWithoutPlacingOrCharging()
    {
        var state = new GameStateService { Money = 9999 };
        var handler = new PlaceComponentHandler(state);

        var response = await handler.Handle(new PlaceComponentCommand("ROT", 2, 2), CancellationToken.None);

        Assert.That(response.Success, Is.False);
        Assert.That(response.Error, Does.Contain("Not enough money"));
        Assert.That(state.Money, Is.EqualTo(9999));
        Assert.That(state.Grid.GetAt(2, 2), Is.Null);
    }

    [Test]
    public async Task SellComponent_PlacedComponent_RefundsFullPurchasePriceAndRemovesConnectors()
    {
        var state = new GameStateService { Money = 10000 };
        var place = new PlaceComponentHandler(state);
        await place.Handle(new PlaceComponentCommand("ROT", 0, 0), CancellationToken.None);
        state.Grid.TryPlace(new MatterContainer((1, 0)));
        state.AddConnector(new Connector((0, 0), PortSide.Right, (1, 0), PortSide.Left,
            new[] { (0, 0) }));

        var response = await new RemoveComponentHandler(state)
            .Handle(new RemoveComponentCommand(0, 0), CancellationToken.None);

        Assert.That(response.Success, Is.True);
        Assert.That(response.MoneyEarned, Is.EqualTo(10000));
        Assert.That(response.RemovedConnectors, Is.EqualTo(1));
        Assert.That(state.Money, Is.EqualTo(10000));
        Assert.That(state.Grid.GetAt(0, 0), Is.Null);
        Assert.That(state.Connectors, Is.Empty);
    }

    [Test]
    public async Task SellComponent_ManuallyCreatedComponent_FallsBackToFirstInstancePrice()
    {
        var state = new GameStateService();
        state.Grid.TryPlace(new RotatorComponent((0, 0)));

        var response = await new RemoveComponentHandler(state)
            .Handle(new RemoveComponentCommand(0, 0), CancellationToken.None);

        Assert.That(response.Success, Is.True);
        Assert.That(response.MoneyEarned, Is.EqualTo(10000));
        Assert.That(state.Money, Is.EqualTo(10000));
    }

    [Test]
    public async Task SellComponent_LockedComponent_FailsWithoutRefund()
    {
        var state = new GameStateService { Money = 500 };
        var component = new RotatorComponent((0, 0)) { PurchasePrice = 10000, IsLocked = true };
        state.Grid.TryPlace(component);

        var response = await new RemoveComponentHandler(state)
            .Handle(new RemoveComponentCommand(0, 0), CancellationToken.None);

        Assert.That(response.Success, Is.False);
        Assert.That(response.MoneyEarned, Is.Zero);
        Assert.That(state.Money, Is.EqualTo(500));
        Assert.That(state.Grid.GetAt(0, 0), Is.SameAs(component));
    }

    [Test]
    public async Task SellComponent_StoredComponent_RefundsFullPurchasePriceAndEmptiesSlot()
    {
        var state = new GameStateService { Money = 250 };
        state.Inventory.AddComponent(new ElectronEmitter((2, 3)) { PurchasePrice = 1100 });

        var response = await new SellComponentHandler(state)
            .Handle(new SellComponentCommand(0), CancellationToken.None);

        Assert.That(response.Success, Is.True);
        Assert.That(response.MoneyEarned, Is.EqualTo(1100));
        Assert.That(response.RemainingMoney, Is.EqualTo(1350));
        Assert.That(state.Inventory.GetComponent(0), Is.Null);
    }

    [Test]
    public async Task SellContainer_IncludesContainerPurchaseRefund()
    {
        var state = new GameStateService();
        var container = new MatterContainer((0, 0), capacity: 2) { PurchasePrice = 1100 };
        container.TryAdd(new Compound(new Atom(4, 0, 0, 0, 5)));
        state.Inventory.AddComponent(container);

        var response = await new SellContainerHandler(state)
            .Handle(new SellContainerCommand(0), CancellationToken.None);

        Assert.That(response.Success, Is.True);
        Assert.That(response.MoneyEarned, Is.EqualTo(1120)); // 20 contents + 1100 refund
        Assert.That(state.Inventory.GetComponent(0), Is.Null);
    }

    [Test]
    public void SellComponents_BulkDelete_RefundsEveryUnlockedComponent()
    {
        var state = new GameStateService();
        state.Grid.TryPlace(new RotatorComponent((0, 0)) { PurchasePrice = 10000 });
        state.Grid.TryPlace(new MirrorComponent((1, 0)) { PurchasePrice = 10500, IsLocked = true });
        state.Grid.TryPlace(new ReverserComponent((2, 0)) { PurchasePrice = 11000 });

        var sold = state.TrySellGridComponents(
            new[] { (0, 0), (1, 0), (2, 0) },
            out var soldCount,
            out var moneyEarned,
            out _);

        Assert.That(sold, Is.True);
        Assert.That(soldCount, Is.EqualTo(2));
        Assert.That(moneyEarned, Is.EqualTo(21000));
        Assert.That(state.Money, Is.EqualTo(21000));
        Assert.That(state.Grid.Count, Is.EqualTo(1));
        Assert.That(state.Grid.GetAt(1, 0), Is.Not.Null);
    }

    [Test]
    public async Task PasteComponents_ChargesPerInstancePricesAndRecordsPurchasePrices()
    {
        var state = new GameStateService { Money = 5000 };
        var handler = new PasteComponentsHandler(state);
        var response = await handler.Handle(new PasteComponentsCommand(
            5, 5,
            new[]
            {
                new ClipboardComponent(new RotatorComponent((0, 0)), 0, 0)
            },
            System.Array.Empty<ClipboardConnector>()), CancellationToken.None);

        // Rotator costs 10000, which exceeds the balance.
        Assert.That(response.Success, Is.False);
        Assert.That(state.Money, Is.EqualTo(5000));
        Assert.That(state.Grid.Count, Is.Zero);

        state.Money = 50000;
        var paid = await handler.Handle(new PasteComponentsCommand(
            5, 5,
            new[]
            {
                new ClipboardComponent(new RotatorComponent((0, 0)), 0, 0),
                new ClipboardComponent(new RotatorComponent((0, 0)), 1, 0)
            },
            System.Array.Empty<ClipboardConnector>()), CancellationToken.None);

        Assert.That(paid.Success, Is.True, paid.Error);
        Assert.That(paid.Cost, Is.EqualTo(20500));
        Assert.That(state.Money, Is.EqualTo(29500));
        Assert.That(state.Grid.GetAt(5, 5)!.PurchasePrice, Is.EqualTo(10000));
        Assert.That(state.Grid.GetAt(6, 5)!.PurchasePrice, Is.EqualTo(10500));
    }

    [Test]
    public void SaveLoad_PreservesComponentPurchasePrice()
    {
        var original = new GameStateService();
        original.Grid.TryPlace(new RotatorComponent((0, 0)) { PurchasePrice = 10500 });
        original.Inventory.AddComponent(new ElectronEmitter((2, 3)) { PurchasePrice = 1100 });

        var snapshot = original.CaptureSave();
        var restored = new GameStateService();
        Assert.That(restored.TryRestoreSave(snapshot), Is.True);

        Assert.That(restored.Grid.GetAt(0, 0)!.PurchasePrice, Is.EqualTo(10500));
        Assert.That(restored.Inventory.GetComponent(0)!.PurchasePrice, Is.EqualTo(1100));
    }
}
