// File: StoreComponentsHandlerTests.cs
// Purpose: Tests moving selected grid components into inventory.
// Part of: Elemental Synthesis - Game Specification

using ElementalSynthesis.Application.Handlers;
using ElementalSynthesis.Application.Services;
using ElementalSynthesis.Core;

namespace ElementalSynthesis.Application.Tests;

[TestFixture]
public class StoreComponentsHandlerTests
{
    [Test]
    public async Task StoreComponentsHandler_MultipleComponents_MovesInstancesAndDropsConnectors()
    {
        var state = new GameStateService();
        var emitter = new ElectronEmitter((0, 0));
        var producer = new AtomProducer((1, 0));
        var container = new MatterContainer((2, 0));
        state.Grid.TryPlace(emitter);
        state.Grid.TryPlace(producer);
        state.Grid.TryPlace(container);
        state.AddConnector(new Connector((0, 0), PortSide.Right, (1, 0), PortSide.Left, Array.Empty<(int X, int Y)>()));
        state.AddConnector(new Connector((1, 0), PortSide.Right, (2, 0), PortSide.Left, Array.Empty<(int X, int Y)>()));
        var handler = new StoreComponentsHandler(state);

        var response = await handler.Handle(
            new StoreComponentsCommand(new[] { (0, 0), (1, 0) }), CancellationToken.None);

        Assert.Multiple(() =>
        {
            Assert.That(response.Success, Is.True);
            Assert.That(response.MovedCount, Is.EqualTo(2));
            Assert.That(response.SkippedLocked, Is.EqualTo(0));
            Assert.That(response.RemovedConnectors, Is.EqualTo(2));
            Assert.That(state.Grid.GetAt(0, 0), Is.Null);
            Assert.That(state.Grid.GetAt(1, 0), Is.Null);
            Assert.That(state.Grid.GetAt(2, 0), Is.SameAs(container));
            Assert.That(state.Inventory.GetComponent(0), Is.SameAs(emitter));
            Assert.That(state.Inventory.GetComponent(1), Is.SameAs(producer));
            Assert.That(state.Inventory.CurrentSlots, Is.EqualTo(2));
            Assert.That(state.Connectors, Is.Empty);
        });
    }

    [Test]
    public async Task StoreComponentsHandler_LockedComponent_IsSkippedAndStaysOnGrid()
    {
        var state = new GameStateService();
        var locked = new ElectronEmitter((0, 0)) { IsLocked = true };
        var unlocked = new AtomProducer((1, 0));
        state.Grid.TryPlace(locked);
        state.Grid.TryPlace(unlocked);
        var handler = new StoreComponentsHandler(state);

        var response = await handler.Handle(
            new StoreComponentsCommand(new[] { (0, 0), (1, 0) }), CancellationToken.None);

        Assert.Multiple(() =>
        {
            Assert.That(response.Success, Is.True);
            Assert.That(response.MovedCount, Is.EqualTo(1));
            Assert.That(response.SkippedLocked, Is.EqualTo(1));
            Assert.That(state.Grid.GetAt(0, 0), Is.SameAs(locked));
            Assert.That(state.Grid.GetAt(1, 0), Is.Null);
            Assert.That(state.Inventory.GetComponent(0), Is.SameAs(unlocked));
        });
    }

    [Test]
    public async Task StoreComponentsHandler_NotEnoughSlots_LeavesEverythingOnGrid()
    {
        var state = new GameStateService();
        for (var slot = 0; slot < state.Inventory.Slots.Length - 1; slot++)
            state.Inventory.AddComponent(new ElectronEmitter((slot, 10)));

        var first = new ElectronEmitter((0, 0));
        var second = new AtomProducer((1, 0));
        state.Grid.TryPlace(first);
        state.Grid.TryPlace(second);
        state.AddConnector(new Connector((0, 0), PortSide.Right, (1, 0), PortSide.Left, Array.Empty<(int X, int Y)>()));
        var handler = new StoreComponentsHandler(state);

        var response = await handler.Handle(
            new StoreComponentsCommand(new[] { (0, 0), (1, 0) }), CancellationToken.None);

        Assert.Multiple(() =>
        {
            Assert.That(response.Success, Is.False);
            Assert.That(response.MovedCount, Is.EqualTo(0));
            Assert.That(response.Error, Does.Contain("1 free slot"));
            Assert.That(state.Grid.GetAt(0, 0), Is.SameAs(first));
            Assert.That(state.Grid.GetAt(1, 0), Is.SameAs(second));
            Assert.That(state.Connectors, Has.Count.EqualTo(1));
            Assert.That(state.Inventory.CurrentSlots, Is.EqualTo(9));
        });
    }

    [Test]
    public async Task StoreComponentsHandler_Container_PreservesStoredContents()
    {
        var state = new GameStateService();
        var matter = new Compound(new Atom(1, 2, 3, 4, 17));
        var container = new MatterContainer((0, 0), capacity: 1);
        Assert.That(container.TryAdd(matter), Is.True);
        state.Grid.TryPlace(container);
        var handler = new StoreComponentsHandler(state);

        var response = await handler.Handle(
            new StoreComponentsCommand(new[] { (0, 0) }), CancellationToken.None);

        Assert.Multiple(() =>
        {
            Assert.That(response.Success, Is.True);
            Assert.That(state.Inventory.GetComponent(0), Is.SameAs(container));
            Assert.That(container.Count, Is.EqualTo(1));
            Assert.That(container.Items.Single().SameAs(matter), Is.True);
        });
    }

    [Test]
    public async Task StoreComponentsHandler_AllLocked_ReturnsFailure()
    {
        var state = new GameStateService();
        state.Grid.TryPlace(new ElectronEmitter((0, 0)) { IsLocked = true });
        var handler = new StoreComponentsHandler(state);

        var response = await handler.Handle(
            new StoreComponentsCommand(new[] { (0, 0) }), CancellationToken.None);

        Assert.Multiple(() =>
        {
            Assert.That(response.Success, Is.False);
            Assert.That(response.SkippedLocked, Is.EqualTo(1));
            Assert.That(response.Error, Is.EqualTo("All selected components are locked"));
            Assert.That(state.Inventory.CurrentSlots, Is.EqualTo(0));
        });
    }
}
