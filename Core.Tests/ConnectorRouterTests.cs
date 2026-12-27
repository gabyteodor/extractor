// File: ConnectorRouterTests.cs
// Purpose: Unit tests for connector routing through empty cells.
// Spec: Section 5 - Connections & Transformation
// Part of: Elemental Synthesis - Game Specification

using NUnit.Framework;
using ElementalSynthesis.Core;

namespace ElementalSynthesis.Core.Tests;

[TestFixture]
public class ConnectorRouterTests
{
    private static ComponentGrid GridWith(params (int X, int Y)[] cells)
    {
        var grid = new ComponentGrid();
        foreach (var (x, y) in cells)
        {
            grid.TryPlace(new Component("ROT", 1, (x, y), 0, (0, 0, 0, 0), (0, 0, 0, 0)));
        }
        return grid;
    }

    [Test]
    public void TryRoute_FacingPortsTwoApart_SingleStraightCell()
    {
        var grid = GridWith((0, 0), (2, 0));

        var routed = ConnectorRouter.TryRoute(grid, System.Array.Empty<Connector>(),
            (0, 0), PortSide.Right, (2, 0), PortSide.Left, out var cells);

        Assert.That(routed, Is.True);
        Assert.That(cells, Is.EqualTo(new[] { (1, 0) }));
    }

    [Test]
    public void TryRoute_LShapedRoute_BendsAtCellCenter()
    {
        var grid = GridWith((0, 0), (2, 2));

        var routed = ConnectorRouter.TryRoute(grid, System.Array.Empty<Connector>(),
            (0, 0), PortSide.Right, (2, 2), PortSide.Top, out var cells);

        Assert.That(routed, Is.True);
        Assert.That(cells, Is.EqualTo(new[] { (1, 0), (2, 0), (2, 1) }));
    }

    [Test]
    public void TryRoute_AdjacentFacingPorts_EmptyPath()
    {
        var grid = GridWith((0, 0), (1, 0));

        var routed = ConnectorRouter.TryRoute(grid, System.Array.Empty<Connector>(),
            (0, 0), PortSide.Right, (1, 0), PortSide.Left, out var cells);

        Assert.That(routed, Is.True);
        Assert.That(cells, Is.Empty);
    }

    [Test]
    public void TryRoute_AdjacentNonFacingPorts_Fails()
    {
        var grid = GridWith((0, 0), (1, 0));

        var routed = ConnectorRouter.TryRoute(grid, System.Array.Empty<Connector>(),
            (0, 0), PortSide.Right, (1, 0), PortSide.Top, out _);

        Assert.That(routed, Is.False);
    }

    [Test]
    public void TryRoute_OccupiedIntermediateCell_Fails()
    {
        var grid = GridWith((0, 0), (1, 0), (2, 0));

        var routed = ConnectorRouter.TryRoute(grid, System.Array.Empty<Connector>(),
            (0, 0), PortSide.Right, (2, 0), PortSide.Left, out _);

        Assert.That(routed, Is.False);
    }

    [Test]
    public void TryRoute_ReservedCell_DetoursAroundIt()
    {
        var grid = GridWith((0, 0), (4, 0));
        var existing = new[]
        {
            new Connector((0, 5), PortSide.Bottom, (4, 5), PortSide.Bottom, new[] { (2, 0) })
        };

        var routed = ConnectorRouter.TryRoute(grid, existing,
            (0, 0), PortSide.Right, (4, 0), PortSide.Left, out var cells);

        Assert.That(routed, Is.True);
        Assert.That(cells, Does.Not.Contain((2, 0)));
        Assert.That(cells.First(), Is.EqualTo((1, 0)));
        Assert.That(cells.Last(), Is.EqualTo((3, 0)));
    }

    [Test]
    public void TryRoute_ReservedStartCell_Fails()
    {
        var grid = GridWith((0, 0), (2, 0));
        var existing = new[]
        {
            new Connector((0, 5), PortSide.Bottom, (2, 5), PortSide.Bottom, new[] { (1, 0) })
        };

        var routed = ConnectorRouter.TryRoute(grid, existing,
            (0, 0), PortSide.Right, (2, 0), PortSide.Left, out _);

        Assert.That(routed, Is.False);
    }

    [Test]
    public void TryRoute_SameComponent_Fails()
    {
        var grid = GridWith((0, 0));

        var routed = ConnectorRouter.TryRoute(grid, System.Array.Empty<Connector>(),
            (0, 0), PortSide.Right, (0, 0), PortSide.Left, out _);

        Assert.That(routed, Is.False);
    }

    [Test]
    public void TryRoute_EnclosedStart_ReturnsFalse()
    {
        var grid = GridWith((0, 0), (4, 0), (2, 0), (1, -1), (1, 1));

        var routed = ConnectorRouter.TryRoute(grid, System.Array.Empty<Connector>(),
            (0, 0), PortSide.Right, (4, 0), PortSide.Left, out var cells);

        Assert.That(routed, Is.False);
        Assert.That(cells, Is.Empty);
    }

    [Test]
    public void TryRoute_EnclosedGoal_ReturnsFalse()
    {
        var grid = GridWith((0, 0), (4, 0), (2, 0), (3, -1), (3, 1));

        var routed = ConnectorRouter.TryRoute(grid, System.Array.Empty<Connector>(),
            (0, 0), PortSide.Right, (4, 0), PortSide.Left, out var cells);

        Assert.That(routed, Is.False);
        Assert.That(cells, Is.Empty);
    }
}
