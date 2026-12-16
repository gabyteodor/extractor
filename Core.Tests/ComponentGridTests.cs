// File: ComponentGridTests.cs
// Purpose: Unit tests for grid occupancy and placement rules.
// Spec: Section 4.1 / Section 16 - grid cells
// Part of: Elemental Synthesis - Game Specification

using NUnit.Framework;
using ElementalSynthesis.Core;

namespace ElementalSynthesis.Core.Tests;

[TestFixture]
public class ComponentGridTests
{
    private static Component NewComponent(string typeId, int x, int y)
    {
        return new Component(typeId, tier: 1, (x, y), rotation: 0, (0, 0, 0, 0), (0, 0, 0, 0));
    }

    [Test]
    public void TryPlace_EmptyCell_Succeeds()
    {
        var grid = new ComponentGrid();

        var placed = grid.TryPlace(NewComponent("ROT", 3, -2));

        Assert.That(placed, Is.True);
        Assert.That(grid.Count, Is.EqualTo(1));
        Assert.That(grid.IsOccupied(3, -2), Is.True);
    }

    [Test]
    public void TryPlace_OccupiedCell_Fails()
    {
        var grid = new ComponentGrid();
        grid.TryPlace(NewComponent("ROT", 3, -2));

        var placed = grid.TryPlace(NewComponent("EE", 3, -2));

        Assert.That(placed, Is.False);
        Assert.That(grid.Count, Is.EqualTo(1));
        Assert.That(grid.GetAt(3, -2)!.TypeId, Is.EqualTo("ROT"));
    }

    [Test]
    public void GetAt_EmptyCell_ReturnsNull()
    {
        var grid = new ComponentGrid();

        Assert.That(grid.GetAt(0, 0), Is.Null);
    }

    [Test]
    public void RemoveAt_OccupiedCell_RemovesComponent()
    {
        var grid = new ComponentGrid();
        grid.TryPlace(NewComponent("ROT", 1, 1));

        var removed = grid.RemoveAt(1, 1);

        Assert.That(removed, Is.True);
        Assert.That(grid.Count, Is.EqualTo(0));
        Assert.That(grid.IsOccupied(1, 1), Is.False);
    }

    [Test]
    public void RemoveAt_EmptyCell_ReturnsFalse()
    {
        var grid = new ComponentGrid();

        Assert.That(grid.RemoveAt(5, 5), Is.False);
    }

    [Test]
    public void TryPlace_NullComponent_Throws()
    {
        var grid = new ComponentGrid();

        Assert.Throws<System.ArgumentNullException>(() => grid.TryPlace(null!));
    }

    [Test]
    public void TryMove_EmptyTarget_MovesComponent()
    {
        var grid = new ComponentGrid();
        grid.TryPlace(NewComponent("ROT", 1, 1));

        var moved = grid.TryMove((1, 1), (-2, 4));

        Assert.That(moved, Is.True);
        Assert.That(grid.GetAt(1, 1), Is.Null);
        Assert.That(grid.GetAt(-2, 4)!.TypeId, Is.EqualTo("ROT"));
        Assert.That(grid.Count, Is.EqualTo(1));
    }

    [Test]
    public void TryMove_OccupiedTarget_Fails()
    {
        var grid = new ComponentGrid();
        grid.TryPlace(NewComponent("ROT", 0, 0));
        grid.TryPlace(NewComponent("EE", 1, 0));

        var moved = grid.TryMove((0, 0), (1, 0));

        Assert.That(moved, Is.False);
        Assert.That(grid.GetAt(0, 0)!.TypeId, Is.EqualTo("ROT"));
    }

    [Test]
    public void TryMove_EmptySource_Fails()
    {
        var grid = new ComponentGrid();

        Assert.That(grid.TryMove((0, 0), (1, 1)), Is.False);
    }

    [Test]
    public void TryMove_SameCell_NoOp()
    {
        var grid = new ComponentGrid();
        grid.TryPlace(NewComponent("ROT", 2, 2));

        Assert.That(grid.TryMove((2, 2), (2, 2)), Is.True);
        Assert.That(grid.Count, Is.EqualTo(1));
    }
}
