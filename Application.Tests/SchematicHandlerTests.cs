// File: SchematicHandlerTests.cs
// Purpose: Unit tests for schematic creation, purchases, usage and persistence.
// Spec: Section 10 - Schematix feature
// Part of: Elemental Synthesis - Game Specification

using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using NUnit.Framework;
using ElementalSynthesis.Application.Handlers;
using ElementalSynthesis.Application.Services;
using ElementalSynthesis.Core;

namespace ElementalSynthesis.Application.Tests;

[TestFixture]
public class SchematicHandlerTests
{
    private static GameStateService UnlockedState(double money = 100_000)
    {
        var state = new GameStateService { Money = money };
        state.TechTree.GetNode(TechTree.SchematixId)!.IsPurchased = true;
        return state;
    }

    private static Schematic CreateSchematic(
        string seller = "seller-1",
        double price = 250,
        bool upgradedEmitter = false)
    {
        var emitter = new ElectronEmitter((0, 0));
        if (upgradedEmitter)
        {
            emitter.Upgrade();
            emitter.Upgrade();
        }

        return new Schematic(
            "Atom line",
            new[]
            {
                new BlueprintComponent(emitter, 0, 0),
                new BlueprintComponent(new AtomProducer((0, 0)), 1, 0)
            },
            new[]
            {
                new BlueprintConnector(0, 0, PortSide.Right, 1, 0, PortSide.Left)
            },
            seller,
            price);
    }

    [Test]
    public async Task CreateSchematicHandler_Locked_DoesNotList()
    {
        var market = new SchematicMarket();
        var state = new GameStateService();
        var handler = new CreateSchematicHandler(state, market);
        var template = CreateSchematic();

        var response = await handler.Handle(new CreateSchematicCommand(
            "Line", 100, "seller-1", template.Components, template.Connections), CancellationToken.None);

        Assert.That(response.Success, Is.False);
        Assert.That(response.Error, Does.Contain("locked"));
        Assert.That(market.Listings, Is.Empty);
    }

    [Test]
    public async Task CreateSchematicHandler_Unlocked_ListsWithSellerPrice()
    {
        var market = new SchematicMarket();
        var state = UnlockedState();
        var handler = new CreateSchematicHandler(state, market);
        var template = CreateSchematic();

        var response = await handler.Handle(new CreateSchematicCommand(
            "My line", 175, "seller-1", template.Components, template.Connections), CancellationToken.None);

        Assert.That(response.Success, Is.True, response.Error);
        Assert.That(market.Listings, Has.Count.EqualTo(1));
        Assert.That(market.Listings[0].Name, Is.EqualTo("My line"));
        Assert.That(market.Listings[0].SchematicPrice, Is.EqualTo(175));
        Assert.That(market.Listings[0].SellerId, Is.EqualTo("seller-1"));
        // Listing is free; no component cost is charged to the seller.
        Assert.That(state.Money, Is.EqualTo(100_000));
    }

    [Test]
    public async Task PurchaseSchematicHandler_ChargesBuyerOnceAndQueuesSellerPayout()
    {
        var market = new SchematicMarket();
        var listing = CreateSchematic(price: 250);
        Assert.That(market.TryList(listing, out _), Is.True);
        var buyer = UnlockedState(money: 1000);
        var handler = new PurchaseSchematicHandler(buyer, market);

        var response = await handler.Handle(
            new PurchaseSchematicCommand(listing.Id, "buyer-1"), CancellationToken.None);

        Assert.That(response.Success, Is.True, response.Error);
        Assert.That(buyer.Money, Is.EqualTo(750));
        Assert.That(buyer.OwnedSchematics, Has.Count.EqualTo(1));
        Assert.That(market.GetPendingEarnings("seller-1"), Is.EqualTo(250));
        Assert.That(market.Listings, Has.Count.EqualTo(1));

        var second = await handler.Handle(
            new PurchaseSchematicCommand(listing.Id, "seller-1"), CancellationToken.None);
        Assert.That(second.Success, Is.False);
        Assert.That(buyer.Money, Is.EqualTo(750));
    }

    [Test]
    public async Task UseSchematicHandler_ConsumesInventoryComponentsPaysCostAndDeploys()
    {
        var state = new GameStateService();
        var schematic = CreateSchematic(price: 0, upgradedEmitter: true);
        Assert.That(state.TryPurchaseSchematic(schematic, out var purchaseError), Is.True, purchaseError);
        state.Money = 100_000;
        state.Inventory.AddComponent(new ElectronEmitter((0, 0)));
        state.Inventory.AddComponent(new AtomProducer((0, 0)));
        var handler = new UseSchematicHandler(state);

        var response = await handler.Handle(new UseSchematicCommand(schematic.Id), CancellationToken.None);

        Assert.That(response.Success, Is.True, response.Error);
        Assert.That(response.FromInventory, Is.EqualTo(2));
        Assert.That(response.FromGrid, Is.EqualTo(0));
        Assert.That(response.Cost, Is.EqualTo(schematic.ComponentCost));
        Assert.That(response.AnchorX, Is.EqualTo(0));
        Assert.That(response.AnchorY, Is.EqualTo(0));
        Assert.That(state.Inventory.CurrentSlots, Is.Zero);
        Assert.That(state.Grid.Count, Is.EqualTo(2));
        Assert.That(((ElectronEmitter)state.Grid.GetAt(0, 0)!).UpgradeLevel, Is.EqualTo(3));
        Assert.That(state.Grid.GetAt(1, 0), Is.InstanceOf<AtomProducer>());
        Assert.That(state.Connectors, Has.Count.EqualTo(1));
        Assert.That(state.Money, Is.EqualTo(100_000 - schematic.ComponentCost));
    }

    [Test]
    public async Task UseSchematic_FallsBackToGridComponentsWhenInventoryIsEmpty()
    {
        var state = new GameStateService();
        var schematic = CreateSchematic(price: 0);
        Assert.That(state.TryPurchaseSchematic(schematic, out _), Is.True);
        state.Money = 100_000;
        state.Grid.TryPlace(new ElectronEmitter((5, 5)));
        state.Grid.TryPlace(new AtomProducer((6, 5)));
        state.AddConnector(new Connector((5, 5), PortSide.Right, (6, 5), PortSide.Left,
            Array.Empty<(int X, int Y)>()));

        var used = state.TryUseSchematic(
            schematic.Id, out var anchor, out var fromInventory, out var fromGrid, out var cost, out var error);

        Assert.That(used, Is.True, error);
        Assert.That(fromInventory, Is.Zero);
        Assert.That(fromGrid, Is.EqualTo(2));
        Assert.That(anchor, Is.EqualTo((0, 0)));
        Assert.That(state.Grid.GetAt(5, 5), Is.Null);
        Assert.That(state.Grid.GetAt(6, 5), Is.Null);
        Assert.That(state.Grid.Count, Is.EqualTo(2));
        Assert.That(state.Grid.GetAt(0, 0), Is.InstanceOf<ElectronEmitter>());
        Assert.That(state.Connectors, Has.Count.EqualTo(1));
        Assert.That(state.Money, Is.EqualTo(100_000 - cost));
    }

    [Test]
    public void UseSchematic_MissingComponents_LeavesStateUnchanged()
    {
        var state = new GameStateService();
        var schematic = CreateSchematic(price: 0);
        Assert.That(state.TryPurchaseSchematic(schematic, out _), Is.True);
        state.Money = 100_000;
        state.Inventory.AddComponent(new ElectronEmitter((0, 0)));
        var moneyBefore = state.Money;

        var used = state.TryUseSchematic(
            schematic.Id, out _, out _, out _, out _, out var error);

        Assert.That(used, Is.False);
        Assert.That(error, Does.Contain("Missing components"));
        Assert.That(state.Inventory.CurrentSlots, Is.EqualTo(1));
        Assert.That(state.Grid.Count, Is.Zero);
        Assert.That(state.Money, Is.EqualTo(moneyBefore));
    }

    [Test]
    public void UseSchematic_NotEnoughMoney_LeavesComponentsAndGridUnchanged()
    {
        var state = new GameStateService();
        var schematic = CreateSchematic(price: 0);
        Assert.That(state.TryPurchaseSchematic(schematic, out _), Is.True);
        state.Inventory.AddComponent(new ElectronEmitter((0, 0)));
        state.Inventory.AddComponent(new AtomProducer((0, 0)));
        state.Money = 1;

        var used = state.TryUseSchematic(
            schematic.Id, out _, out _, out _, out _, out var error);

        Assert.That(used, Is.False);
        Assert.That(error, Does.Contain("Not enough money"));
        Assert.That(state.Inventory.CurrentSlots, Is.EqualTo(2));
        Assert.That(state.Grid.Count, Is.Zero);
        Assert.That(state.Money, Is.EqualTo(1));
    }

    [Test]
    public void OwnedSchematics_RoundTripThroughSaveFile()
    {
        var state = UnlockedState(money: 10_000);
        var schematic = CreateSchematic(price: 250, upgradedEmitter: true);
        Assert.That(state.TryPurchaseSchematic(schematic, out var error), Is.True, error);

        var save = GameSaveSerializer.Deserialize(GameSaveSerializer.Serialize(state.CaptureSave()));
        var restored = new GameStateService();

        Assert.That(restored.TryRestoreSave(save), Is.True);
        Assert.That(restored.OwnedSchematics, Has.Count.EqualTo(1));
        Assert.That(restored.OwnedSchematics[0].Id, Is.EqualTo(schematic.Id));
        Assert.That(restored.OwnedSchematics[0].SchematicPrice, Is.EqualTo(250));
        Assert.That(((ElectronEmitter)restored.OwnedSchematics[0].Components[0].Template).UpgradeLevel,
            Is.EqualTo(3));
        Assert.That(restored.Money, Is.EqualTo(9_750));
    }

    [Test]
    public async Task DelistSchematicHandler_RemovesOnlySellersListing()
    {
        var market = new SchematicMarket();
        var listing = CreateSchematic(price: 125);
        Assert.That(market.TryList(listing, out _), Is.True);
        var handler = new DelistSchematicHandler(market);

        var wrong = await handler.Handle(
            new DelistSchematicCommand(listing.Id, "buyer-1"), CancellationToken.None);
        var right = await handler.Handle(
            new DelistSchematicCommand(listing.Id, "seller-1"), CancellationToken.None);

        Assert.That(wrong.Success, Is.False);
        Assert.That(right.Success, Is.True, right.Error);
        Assert.That(market.Listings, Is.Empty);
    }

    [Test]
    public void UseSchematic_MixedInventoryAndUnlockedGrid_ConsumesBothSources()
    {
        var state = new GameStateService { Money = 100_000 };
        var schematic = CreateSchematic(price: 0);
        Assert.That(state.TryPurchaseSchematic(schematic, out var purchaseError), Is.True, purchaseError);
        state.Inventory.AddComponent(new ElectronEmitter((0, 0)));
        var gridAp = new AtomProducer((5, 5));
        var lockedAp = new AtomProducer((6, 5)) { IsLocked = true };
        state.Grid.TryPlace(gridAp);
        state.Grid.TryPlace(lockedAp);
        var moneyBefore = state.Money;

        var used = state.TryUseSchematic(
            schematic.Id, out var anchor, out var fromInventory, out var fromGrid, out var cost, out var error);

        Assert.Multiple(() =>
        {
            Assert.That(used, Is.True, error);
            Assert.That(anchor, Is.EqualTo((0, 0)));
            Assert.That(fromInventory, Is.EqualTo(1));
            Assert.That(fromGrid, Is.EqualTo(1));
            Assert.That(cost, Is.EqualTo(schematic.ComponentCost));
            Assert.That(state.Money, Is.EqualTo(moneyBefore - cost));
            Assert.That(state.Inventory.CurrentSlots, Is.Zero);
            Assert.That(state.Grid.GetAt(5, 5), Is.Null);
            Assert.That(state.Grid.GetAt(6, 5), Is.SameAs(lockedAp));
            Assert.That(state.Grid.GetAt(0, 0), Is.InstanceOf<ElectronEmitter>());
            Assert.That(state.Grid.GetAt(1, 0), Is.InstanceOf<AtomProducer>());
        });
    }

    [Test]
    public void UseSchematic_LockedGridComponent_IsNotConsumed()
    {
        var state = new GameStateService { Money = 100_000 };
        var schematic = CreateSchematic(price: 0);
        Assert.That(state.TryPurchaseSchematic(schematic, out var purchaseError), Is.True, purchaseError);
        state.Inventory.AddComponent(new ElectronEmitter((0, 0)));
        var lockedAp = new AtomProducer((5, 5)) { IsLocked = true };
        state.Grid.TryPlace(lockedAp);
        var moneyBefore = state.Money;

        var used = state.TryUseSchematic(
            schematic.Id, out _, out _, out _, out _, out var error);

        Assert.Multiple(() =>
        {
            Assert.That(used, Is.False);
            Assert.That(error, Does.Contain("Missing components"));
            Assert.That(state.Inventory.CurrentSlots, Is.EqualTo(1));
            Assert.That(state.Grid.GetAt(5, 5), Is.SameAs(lockedAp));
            Assert.That(state.Grid.Count, Is.EqualTo(1));
            Assert.That(state.Money, Is.EqualTo(moneyBefore));
            Assert.That(state.Connectors, Is.Empty);
        });
    }

    [Test]
    public void UseSchematic_NoFreeAnchor_RollsBackInventoryGridAndConnectors()
    {
        var schematic = new Schematic(
            "Huge pair",
            new[]
            {
                new BlueprintComponent(new ElectronEmitter((0, 0)), 0, 0),
                new BlueprintComponent(new ElectronEmitter((0, 0)), 1025, 1025)
            },
            Array.Empty<BlueprintConnector>(),
            "seller-1",
            0);
        var state = new GameStateService { Money = 100_000 };
        Assert.That(state.TryPurchaseSchematic(schematic, out var purchaseError), Is.True, purchaseError);
        state.Inventory.AddComponent(new ElectronEmitter((0, 0)));
        var gridEmitter = new ElectronEmitter((5, 5));
        state.Grid.TryPlace(gridEmitter);
        state.Grid.TryPlace(new AtomProducer((6, 5)));
        state.AddConnector(new Connector((5, 5), PortSide.Right, (6, 5), PortSide.Left,
            Array.Empty<(int X, int Y)>()));
        var blocker = new RotatorComponent((512, 512)) { IsLocked = true };
        state.Grid.TryPlace(blocker);
        var moneyBefore = state.Money;

        var used = state.TryUseSchematic(
            schematic.Id, out _, out _, out _, out _, out var error);

        Assert.Multiple(() =>
        {
            Assert.That(used, Is.False);
            Assert.That(error, Does.Contain("No free 1026x1026 area"));
            Assert.That(state.Money, Is.EqualTo(moneyBefore));
            Assert.That(state.Inventory.CurrentSlots, Is.EqualTo(1));
            Assert.That(state.Inventory.GetComponent(0), Is.InstanceOf<ElectronEmitter>());
            Assert.That(state.Grid.GetAt(5, 5), Is.SameAs(gridEmitter));
            Assert.That(state.Grid.GetAt(6, 5), Is.InstanceOf<AtomProducer>());
            Assert.That(state.Grid.GetAt(512, 512), Is.SameAs(blocker));
            Assert.That(state.Connectors, Has.Count.EqualTo(1));
            Assert.That(state.Connectors[0].From, Is.EqualTo((5, 5)));
            Assert.That(state.Connectors[0].To, Is.EqualTo((6, 5)));
        });
    }

    [Test]
    public void UseSchematic_PreservesFixedConnectorOutputRoles()
    {
        var state = new GameStateService { Money = 100_000 };
        var schematic = new Schematic(
            "Roles",
            new[]
            {
                new BlueprintComponent(
                    new CompoundNumberFilter((0, 0)) { Mode = "exact", Value = 5 }, 0, 0),
                new BlueprintComponent(new MatterContainer((0, 0)), 2, 0),
                new BlueprintComponent(new MatterContainer((0, 0)), 0, 2)
            },
            new[]
            {
                new BlueprintConnector(0, 0, PortSide.Bottom, 0, 2, PortSide.Top,
                    Array.Empty<(int X, int Y)>(), 1),
                new BlueprintConnector(0, 0, PortSide.Right, 2, 0, PortSide.Left,
                    Array.Empty<(int X, int Y)>(), 0)
            },
            "seller-1",
            0);
        Assert.That(state.TryPurchaseSchematic(schematic, out var purchaseError), Is.True, purchaseError);
        state.Inventory.AddComponent(new CompoundNumberFilter((0, 0)));
        state.Inventory.AddComponent(new MatterContainer((0, 0)));
        state.Inventory.AddComponent(new MatterContainer((0, 0)));

        var used = state.TryUseSchematic(
            schematic.Id, out var anchor, out _, out _, out _, out var error);

        Assert.That(used, Is.True, error);
        Assert.That(anchor, Is.EqualTo((0, 0)));
        Assert.That(state.Connectors, Has.Count.EqualTo(2));
        var bottom = state.Connectors.Single(connector => connector.To == (0, 2));
        var right = state.Connectors.Single(connector => connector.To == (2, 0));
        Assert.That(bottom.OutputIndex, Is.EqualTo(1));
        Assert.That(right.OutputIndex, Is.EqualTo(0));
    }

    [Test]
    public void TryRestoreSave_MalformedOwnedSchematic_IsRejectedWithoutChangingState()
    {
        var source = UnlockedState(money: 10_000);
        var schematic = CreateSchematic(price: 250);
        Assert.That(source.TryPurchaseSchematic(schematic, out var purchaseError), Is.True, purchaseError);
        var save = GameSaveSerializer.Deserialize(GameSaveSerializer.Serialize(source.CaptureSave()));
        Assert.That(save, Is.Not.Null);
        save!.OwnedSchematics[0].Components[0].TypeId = "NOPE";

        var live = new GameStateService { Money = 777 };
        live.Grid.TryPlace(new ElectronEmitter((4, 4)));

        Assert.Multiple(() =>
        {
            Assert.That(live.TryRestoreSave(save), Is.False);
            Assert.That(live.Money, Is.EqualTo(777));
            Assert.That(live.Grid.Count, Is.EqualTo(1));
            Assert.That(live.Grid.GetAt(4, 4), Is.InstanceOf<ElectronEmitter>());
            Assert.That(live.OwnedSchematics, Is.Empty);
        });
    }
}
