// File: ConnectorTests.cs
// Purpose: Tests for connector value equality and hashing.
// Part of: Elemental Synthesis - Game Specification

using System.Collections.Generic;
using ElementalSynthesis.Core;
using NUnit.Framework;

namespace ElementalSynthesis.Core.Tests;

[TestFixture]
public class ConnectorTests
{
    [Test]
    public void Equals_ValueEquivalentCells_ReturnsTrue()
    {
        var first = CreateConnector(new[] { (1, 0), (1, 1) });
        var second = CreateConnector(new[] { (1, 0), (1, 1) });

        Assert.That(first.Cells, Is.Not.SameAs(second.Cells));
        Assert.That(first, Is.EqualTo(second));
        Assert.That(first == second, Is.True);
    }

    [Test]
    public void GetHashCode_ValueEquivalentCells_ReturnsSameHashCode()
    {
        var first = CreateConnector(new[] { (1, 0), (1, 1) });
        var second = CreateConnector(new[] { (1, 0), (1, 1) });
        var connectors = new HashSet<Connector> { first, second };

        Assert.That(first.GetHashCode(), Is.EqualTo(second.GetHashCode()));
        Assert.That(connectors, Has.Count.EqualTo(1));
    }

    [Test]
    public void Equals_DifferentCellOrder_ReturnsFalse()
    {
        var first = CreateConnector(new[] { (1, 0), (1, 1) });
        var second = CreateConnector(new[] { (1, 1), (1, 0) });

        Assert.That(first, Is.Not.EqualTo(second));
    }

    [Test]
    public void Equals_DifferentOutputIndex_ReturnsFalse()
    {
        var first = CreateConnector(new[] { (1, 0) });
        var second = first with { OutputIndex = 1 };

        Assert.That(first, Is.Not.EqualTo(second));
    }

    private static Connector CreateConnector((int X, int Y)[] cells) =>
        new((0, 0), PortSide.Right, (2, 0), PortSide.Left, cells, 0);
}
