// File: PlaceComponentHandlerTests.cs
// Purpose: Unit tests for the PlaceComponentHandler.
// Spec: Section 14 / M2 - placement dispatched as MediatR command
// Part of: Elemental Synthesis - Game Specification

using NUnit.Framework;
using ElementalSynthesis.Application.Services;
using ElementalSynthesis.Application.Handlers;
using System.Threading;

namespace ElementalSynthesis.Application.Tests;

[TestFixture]
public class PlaceComponentHandlerTests
{
    [Test]
    public async Task PlaceComponentHandler_ValidType_PlacesOnGrid()
    {
        var gameState = new GameStateService { Money = 20000 };
        var handler = new PlaceComponentHandler(gameState);

        var response = await handler.Handle(new PlaceComponentCommand("ROT", 4, -3), CancellationToken.None);

        Assert.That(response.Success, Is.True);
        Assert.That(response.Error, Is.Null);
        Assert.That(response.Cost, Is.EqualTo(10000));
        Assert.That(gameState.Money, Is.EqualTo(10000));
        Assert.That(gameState.Grid.Count, Is.EqualTo(1));
        var placed = gameState.Grid.GetAt(4, -3);
        Assert.That(placed, Is.Not.Null);
        Assert.That(placed!.TypeId, Is.EqualTo("ROT"));
        Assert.That(placed.Rotation, Is.EqualTo(0));
    }

    [Test]
    public async Task PlaceComponentHandler_OccupiedCell_ReturnsFailure()
    {
        var gameState = new GameStateService { Money = 20000 };
        var handler = new PlaceComponentHandler(gameState);
        await handler.Handle(new PlaceComponentCommand("ROT", 0, 0), CancellationToken.None);

        var response = await handler.Handle(new PlaceComponentCommand("CON", 0, 0), CancellationToken.None);

        Assert.That(response.Success, Is.False);
        Assert.That(response.Error, Is.EqualTo("Cell (0, 0) is already occupied"));
        Assert.That(gameState.Grid.Count, Is.EqualTo(1));
        Assert.That(gameState.Money, Is.EqualTo(10000));
    }

    [Test]
    public async Task PlaceComponentHandler_UnknownType_ReturnsFailure()
    {
        var gameState = new GameStateService();
        var handler = new PlaceComponentHandler(gameState);

        var response = await handler.Handle(new PlaceComponentCommand("nope", 1, 1), CancellationToken.None);

        Assert.That(response.Success, Is.False);
        Assert.That(response.Error, Is.EqualTo("Unknown component type: nope"));
        Assert.That(gameState.Grid.Count, Is.EqualTo(0));
    }

    [Test]
    public async Task PlaceComponentHandler_ConnectorCell_ReturnsFailure()
    {
        var gameState = new GameStateService();
        gameState.Grid.TryPlace(new ElementalSynthesis.Core.Component("ROT", 1, (0, 0), 0, (0, 0, 0, 0), (0, 0, 0, 0)));
        gameState.Grid.TryPlace(new ElementalSynthesis.Core.Component("EE", 1, (2, 0), 0, (0, 0, 0, 0), (0, 0, 0, 0)));
        gameState.AddConnector(new ElementalSynthesis.Core.Connector(
            (0, 0), ElementalSynthesis.Core.PortSide.Right, (2, 0), ElementalSynthesis.Core.PortSide.Left, new[] { (1, 0) }));
        var handler = new PlaceComponentHandler(gameState);

        var response = await handler.Handle(new PlaceComponentCommand("CON", 1, 0), CancellationToken.None);

        Assert.That(response.Success, Is.False);
        Assert.That(response.Error, Is.EqualTo("Cell (1, 0) is crossed by a connector"));
    }

    [Test]
    public async Task PlaceComponentHandler_ProductionTypes_CreateRuntimeComponents()
    {
        var gameState = new GameStateService { Money = 100000 };
        gameState.TechTree.MaxOutAllNodes();
        var handler = new PlaceComponentHandler(gameState);

        await handler.Handle(new PlaceComponentCommand("EE", 0, 0), CancellationToken.None);
        await handler.Handle(new PlaceComponentCommand("CS", 1, 0), CancellationToken.None);
        await handler.Handle(new PlaceComponentCommand("AP", 2, 0), CancellationToken.None);
        await handler.Handle(new PlaceComponentCommand("CON", 3, 0), CancellationToken.None);

        Assert.That(gameState.Grid.GetAt(0, 0), Is.InstanceOf<ElementalSynthesis.Core.ElectronEmitter>());
        Assert.That(gameState.Grid.GetAt(1, 0), Is.InstanceOf<ElementalSynthesis.Core.CoreStabilizer>());
        Assert.That(gameState.Grid.GetAt(2, 0), Is.InstanceOf<ElementalSynthesis.Core.AtomProducer>());
        Assert.That(gameState.Grid.GetAt(3, 0), Is.InstanceOf<ElementalSynthesis.Core.MatterContainer>());
        Assert.That(gameState.Money, Is.EqualTo(96000));
    }

    [Test]
    public async Task PlaceComponentHandler_TechGatedType_PlacesAfterUnlockPurchase()
    {
        var gameState = new GameStateService { Money = 100000 };
        var handler = new PlaceComponentHandler(gameState);

        var locked = await handler.Handle(new PlaceComponentCommand("EE", 0, 0), CancellationToken.None);
        gameState.TechTree.Money = 50;
        Assert.That(gameState.TechTree.PurchaseNode("ee_unlock"), Is.True);
        var unlocked = await handler.Handle(new PlaceComponentCommand("EE", 0, 0), CancellationToken.None);

        Assert.That(locked.Success, Is.False);
        Assert.That(locked.Error, Does.Contain("locked"));
        Assert.That(unlocked.Success, Is.True, unlocked.Error);
        Assert.That(gameState.Grid.GetAt(0, 0), Is.InstanceOf<ElementalSynthesis.Core.ElectronEmitter>());
    }

    [Test]
    public async Task PlaceComponentHandler_CatalogTypes_OnlyUnlockedOnesPlaceable()
    {
        var gameState = new GameStateService { Money = 100_000_000 };
        var handler = new PlaceComponentHandler(gameState);

        var cell = 0;
        var placed = 0;
        foreach (var entry in ElementalSynthesis.Core.ComponentCatalog.All)
        {
            var unlocked = ElementalSynthesis.Core.ComponentCatalog.IsUnlocked(entry, gameState.TechTree);
            var response = await handler.Handle(new PlaceComponentCommand(entry.TypeId, cell, 0), CancellationToken.None);
            Assert.That(response.Success, Is.EqualTo(unlocked), entry.TypeId);
            if (response.Success) placed++;
            cell++;
        }

        Assert.That(gameState.Grid.Count, Is.EqualTo(placed));
    }
}
