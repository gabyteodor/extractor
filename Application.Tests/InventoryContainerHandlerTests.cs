// File: InventoryContainerHandlerTests.cs
// Purpose: Tests full-container storage, restoration, and content selling.
// Part of: Elemental Synthesis - Game Specification

using ElementalSynthesis.Application.Handlers;
using ElementalSynthesis.Application.Services;
using ElementalSynthesis.Core;

namespace ElementalSynthesis.Application.Tests;

[TestFixture]
public class InventoryContainerHandlerTests
{
    [Test]
    public async Task StoreContainerHandler_FullContainer_PreservesInstanceAndContents()
    {
        var state = new GameStateService();
        var container = FullContainer((2, 0),
            new Compound(new Atom(4, 0, 0, 0, 5)),
            new Compound(new Atom(1, 2, 3, 4, 17)));
        state.Grid.TryPlace(container);
        state.Grid.TryPlace(new AtomProducer((0, 0)));
        state.AddConnector(new Connector((0, 0), PortSide.Right, (2, 0), PortSide.Left, new[] { (1, 0) }));
        var handler = new StoreContainerHandler(state);

        var response = await handler.Handle(new StoreContainerCommand(2, 0), CancellationToken.None);

        Assert.Multiple(() =>
        {
            Assert.That(response.Success, Is.True);
            Assert.That(response.SlotIndex, Is.EqualTo(0));
            Assert.That(state.Inventory.GetComponent(0), Is.SameAs(container));
            Assert.That(container.Count, Is.EqualTo(2));
            Assert.That(container.GroupedItems.Sum(group => group.Count), Is.EqualTo(2));
            Assert.That(state.Grid.GetAt(2, 0), Is.Null);
            Assert.That(state.Connectors, Is.Empty);
        });
    }

    [Test]
    public async Task StoreContainerHandler_EfficientHandling_LeavesConnectedEmptyReplacement()
    {
        var state = new GameStateService();
        var container = FullContainer((2, 0),
            new Compound(new Atom(4, 0, 0, 0, 5)),
            new Compound(new Atom(1, 2, 3, 4, 17)));
        container.Rotation = 90;
        state.Grid.TryPlace(container);
        state.Grid.TryPlace(new AtomProducer((0, 0)));
        var connector = new Connector((0, 0), PortSide.Right, (2, 0), PortSide.Left, new[] { (1, 0) }, 0);
        state.AddConnector(connector);
        Assert.That(state.TechTree.PurchaseNode(TechTree.EfficientHandlingId), Is.True);
        var handler = new StoreContainerHandler(state);

        var response = await handler.Handle(new StoreContainerCommand(2, 0), CancellationToken.None);

        Assert.That(response.Success, Is.True);
        Assert.That(state.Inventory.GetComponent(response.SlotIndex), Is.SameAs(container));
        Assert.That(container.Count, Is.EqualTo(2));
        var replacement = state.Grid.GetAt(2, 0) as MatterContainer;
        Assert.That(replacement, Is.Not.Null);
        Assert.That(replacement, Is.Not.SameAs(container));
        Assert.That(replacement!.Count, Is.EqualTo(0));
        Assert.That(replacement.Capacity, Is.EqualTo(container.Capacity));
        Assert.That(replacement.Rotation, Is.EqualTo(90));
        Assert.That(replacement.IsFull, Is.False);
        Assert.That(state.Connectors, Has.Count.EqualTo(1));
        Assert.That(state.Connectors[0], Is.SameAs(connector));
    }

    [Test]
    public async Task StoreContainerHandler_LockedFullContainer_StaysOnGridWithConnectors()
    {
        var state = new GameStateService();
        var container = FullContainer((2, 0), new Compound(new Atom(4, 0, 0, 0, 5)));
        container.IsLocked = true;
        state.Grid.TryPlace(container);
        state.Grid.TryPlace(new AtomProducer((0, 0)));
        state.AddConnector(new Connector((0, 0), PortSide.Right, (2, 0), PortSide.Left, new[] { (1, 0) }));
        var handler = new StoreContainerHandler(state);

        var response = await handler.Handle(new StoreContainerCommand(2, 0), CancellationToken.None);

        Assert.Multiple(() =>
        {
            Assert.That(response.Success, Is.False);
            Assert.That(response.Error, Does.Contain("locked"));
            Assert.That(state.Grid.GetAt(2, 0), Is.SameAs(container));
            Assert.That(state.Inventory.CurrentSlots, Is.Zero);
            Assert.That(state.Connectors, Has.Count.EqualTo(1));
        });
    }

    [Test]
    public async Task StoreContainerHandler_PartiallyFilledContainer_LeavesItOnGrid()
    {
        var state = new GameStateService();
        var container = new MatterContainer((1, 0), capacity: 2);
        container.TryAdd(new Compound(new Atom(4, 0, 0, 0, 5)));
        state.Grid.TryPlace(container);
        var handler = new StoreContainerHandler(state);

        var response = await handler.Handle(new StoreContainerCommand(1, 0), CancellationToken.None);

        Assert.Multiple(() =>
        {
            Assert.That(response.Success, Is.False);
            Assert.That(response.Error, Is.EqualTo("Only a full container can be moved to inventory"));
            Assert.That(state.Grid.GetAt(1, 0), Is.SameAs(container));
            Assert.That(state.Inventory.CurrentSlots, Is.EqualTo(0));
        });
    }

    [Test]
    public async Task StoreContainerHandler_FullInventory_LeavesContainerAndConnectorsOnGrid()
    {
        var state = new GameStateService();
        for (var slot = 0; slot < state.Inventory.Slots.Length; slot++)
            state.Inventory.AddComponent(new ElectronEmitter((slot, 10)));

        var container = FullContainer((2, 0), new Compound(new Atom(4, 0, 0, 0, 5)));
        state.Grid.TryPlace(container);
        state.Grid.TryPlace(new AtomProducer((0, 0)));
        state.AddConnector(new Connector((0, 0), PortSide.Right, (2, 0), PortSide.Left, new[] { (1, 0) }));
        var handler = new StoreContainerHandler(state);

        var response = await handler.Handle(new StoreContainerCommand(2, 0), CancellationToken.None);

        Assert.Multiple(() =>
        {
            Assert.That(response.Success, Is.False);
            Assert.That(response.Error, Is.EqualTo("Inventory is full"));
            Assert.That(state.Grid.GetAt(2, 0), Is.SameAs(container));
            Assert.That(state.Connectors, Has.Count.EqualTo(1));
        });
    }

    [Test]
    public async Task RestoreComponentHandler_EmptyGrid_RestoresContainerAtOriginalLocation()
    {
        var state = new GameStateService();
        var matter = new Compound(new Atom(1, 2, 3, 4, 17));
        var container = FullContainer((5, 5), matter);
        container.Rotation = 90;
        state.Inventory.AddComponent(container);
        var handler = new RestoreComponentHandler(state);

        var response = await handler.Handle(new RestoreComponentCommand(0), CancellationToken.None);

        Assert.Multiple(() =>
        {
            Assert.That(response.Success, Is.True);
            Assert.That((response.X, response.Y), Is.EqualTo((5, 5)));
            Assert.That(response.UsedOriginalLocation, Is.True);
            Assert.That((response.OriginalX, response.OriginalY), Is.EqualTo((5, 5)));
            Assert.That(state.Grid.GetAt(5, 5), Is.SameAs(container));
            Assert.That(container.Rotation, Is.EqualTo(90));
            Assert.That(container.Items.Single().SameAs(matter), Is.True);
            Assert.That(state.Inventory.CurrentSlots, Is.EqualTo(0));
        });
    }

    [Test]
    public async Task RestoreComponentHandler_StoredEmitter_RestoresConfiguration()
    {
        var state = new GameStateService();
        var emitter = new ElectronEmitter((5, 5));
        emitter.Upgrade();
        state.Inventory.AddComponent(emitter);
        var handler = new RestoreComponentHandler(state);

        var response = await handler.Handle(new RestoreComponentCommand(0), CancellationToken.None);

        Assert.Multiple(() =>
        {
            Assert.That(response.Success, Is.True);
            Assert.That(state.Grid.GetAt(response.X, response.Y), Is.SameAs(emitter));
            Assert.That(emitter.UpgradeLevel, Is.EqualTo(2));
            Assert.That(response.UsedOriginalLocation, Is.True);
            Assert.That(state.Inventory.CurrentSlots, Is.EqualTo(0));
        });
    }

    [Test]
    public async Task RestoreComponentHandler_OriginalCellOccupied_RestoresAtFirstAvailableCell()
    {
        var state = new GameStateService();
        state.Grid.TryPlace(new ElectronEmitter((0, 0)));
        state.Grid.TryPlace(new ElectronEmitter((5, 5)));
        state.AddConnector(new Connector((0, 0), PortSide.Right, (2, 0), PortSide.Left, new[] { (-1, -1) }));
        state.Inventory.AddComponent(FullContainer((5, 5), new Compound(new Atom(4, 0, 0, 0, 5))));
        var handler = new RestoreComponentHandler(state);

        var response = await handler.Handle(new RestoreComponentCommand(0), CancellationToken.None);

        Assert.Multiple(() =>
        {
            Assert.That(response.Success, Is.True);
            Assert.That((response.X, response.Y), Is.EqualTo((0, -1)));
            Assert.That(response.UsedOriginalLocation, Is.False);
            Assert.That((response.OriginalX, response.OriginalY), Is.EqualTo((5, 5)));
            Assert.That(state.Grid.GetAt(0, -1), Is.InstanceOf<MatterContainer>());
        });
    }

    [Test]
    public async Task RestoreComponentHandler_EmptySlot_ReturnsFailure()
    {
        var state = new GameStateService();
        var handler = new RestoreComponentHandler(state);

        var response = await handler.Handle(new RestoreComponentCommand(3), CancellationToken.None);

        Assert.Multiple(() =>
        {
            Assert.That(response.Success, Is.False);
            Assert.That(response.Error, Is.EqualTo("No component in inventory slot 4"));
            Assert.That(state.Grid.Count, Is.EqualTo(0));
        });
    }

    [Test]
    public async Task SellContainerHandler_StoredAtoms_CreditsCombinedValueAndConsumesContainer()
    {
        var state = new GameStateService { Money = 7 };
        var container = FullContainer((0, 0),
            new Compound(new Atom(4, 0, 0, 0, 5)),
            new Compound(new Atom(4, 0, 0, 0, 10)));
        state.Inventory.AddComponent(container);
        var handler = new SellContainerHandler(state);

        var response = await handler.Handle(new SellContainerCommand(0), CancellationToken.None);

        Assert.Multiple(() =>
        {
            Assert.That(response.Success, Is.True);
            Assert.That(response.MoneyEarned, Is.EqualTo(60));
            Assert.That(response.RemainingMoney, Is.EqualTo(67));
            Assert.That(state.Money, Is.EqualTo(67));
            Assert.That(state.Inventory.CurrentSlots, Is.EqualTo(0));
        });
    }

    [Test]
    public async Task SellContainerHandler_NonContainerSlot_DoesNotChangeMoneyOrInventory()
    {
        var state = new GameStateService { Money = 25 };
        state.Inventory.AddComponent(new ElectronEmitter((0, 0)));
        var handler = new SellContainerHandler(state);

        var response = await handler.Handle(new SellContainerCommand(0), CancellationToken.None);

        Assert.Multiple(() =>
        {
            Assert.That(response.Success, Is.False);
            Assert.That(response.MoneyEarned, Is.EqualTo(0));
            Assert.That(state.Money, Is.EqualTo(25));
            Assert.That(state.Inventory.CurrentSlots, Is.EqualTo(1));
        });
    }

    [Test]
    public async Task PurgeInventoryContainerHandler_StoredAtoms_EmptiesContainerButKeepsIt()
    {
        var state = new GameStateService();
        var container = FullContainer((0, 0),
            new Compound(new Atom(4, 0, 0, 0, 5)),
            new Compound(new Atom(1, 2, 3, 4, 17)));
        state.Inventory.AddComponent(container);
        var handler = new PurgeInventoryContainerHandler(state);

        var response = await handler.Handle(new PurgeInventoryContainerCommand(0), CancellationToken.None);

        Assert.Multiple(() =>
        {
            Assert.That(response.Success, Is.True);
            Assert.That(response.PurgedCount, Is.EqualTo(2));
            Assert.That(container.Count, Is.Zero);
            Assert.That(state.Inventory.GetComponent(0), Is.SameAs(container));
        });
    }

    [Test]
    public async Task PurgeInventoryContainerHandler_EmptySlot_ReturnsFailure()
    {
        var state = new GameStateService();
        var handler = new PurgeInventoryContainerHandler(state);

        var response = await handler.Handle(new PurgeInventoryContainerCommand(2), CancellationToken.None);

        Assert.Multiple(() =>
        {
            Assert.That(response.Success, Is.False);
            Assert.That(response.PurgedCount, Is.Zero);
            Assert.That(response.Error, Is.EqualTo("No container in inventory slot 3"));
        });
    }

    [Test]
    public async Task PurgeGridContainerHandler_PlacedContainer_EmptiesItAndKeepsItOnGrid()
    {
        var state = new GameStateService();
        var container = FullContainer((1, 0), new Compound(new Atom(4, 0, 0, 0, 5)));
        state.Grid.TryPlace(container);
        var handler = new PurgeGridContainerHandler(state);

        var response = await handler.Handle(new PurgeGridContainerCommand(1, 0), CancellationToken.None);

        Assert.Multiple(() =>
        {
            Assert.That(response.Success, Is.True);
            Assert.That(response.PurgedCount, Is.EqualTo(1));
            Assert.That(container.Count, Is.Zero);
            Assert.That(state.Grid.GetAt(1, 0), Is.SameAs(container));
        });
    }

    [Test]
    public async Task PurgeGridContainerHandler_NoContainer_ReturnsFailure()
    {
        var state = new GameStateService();
        var handler = new PurgeGridContainerHandler(state);

        var response = await handler.Handle(new PurgeGridContainerCommand(3, -1), CancellationToken.None);

        Assert.Multiple(() =>
        {
            Assert.That(response.Success, Is.False);
            Assert.That(response.Error, Is.EqualTo("No container at (3, -1)"));
        });
    }

    private static MatterContainer FullContainer((int X, int Y) position, params Compound[] items)
    {
        var container = new MatterContainer(position, capacity: items.Length);
        foreach (var item in items) Assert.That(container.TryAdd(item), Is.True);
        return container;
    }
}
