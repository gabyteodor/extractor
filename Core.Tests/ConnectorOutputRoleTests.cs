// File: ConnectorOutputRoleTests.cs
// Purpose: Unit tests for fixed connector output role slot resolution.
// Spec: Section 4.9 / 4.10 / 4.11 / 5 - output roles
// Part of: Elemental Synthesis - Game Specification

using System;
using NUnit.Framework;
using ElementalSynthesis.Core;

namespace ElementalSynthesis.Core.Tests;

[TestFixture]
public class ConnectorOutputRoleTests
{
    private static Connector MakeConnector(int fromX, PortSide fromSide, int toX, int outputIndex) =>
        new((fromX, 0), fromSide, (toX, 0), PortSide.Left,
            Array.Empty<(int X, int Y)>(), outputIndex);

    [Test]
    public void GetOutputSlots_ExplicitRoles_ArePlacedBySlotNotListOrder()
    {
        var win = MakeConnector(0, PortSide.Top, 1, 2);
        var fail = MakeConnector(0, PortSide.Bottom, 2, 0);
        var success = MakeConnector(0, PortSide.Right, 3, 1);

        var slots = ConnectionRules.GetOutputSlots((0, 0), "PM", new[] { win, fail, success });

        Assert.That(slots, Has.Length.EqualTo(3));
        Assert.That(slots[0], Is.SameAs(fail));
        Assert.That(slots[1], Is.SameAs(success));
        Assert.That(slots[2], Is.SameAs(win));
    }

    [Test]
    public void GetOutputSlots_LegacyConnectors_FillRemainingSlotsInListOrder()
    {
        var legacyFirst = MakeConnector(0, PortSide.Right, 1, -1);
        var explicitFail = MakeConnector(0, PortSide.Bottom, 2, 0);
        var legacySecond = MakeConnector(0, PortSide.Top, 3, -1);

        var slots = ConnectionRules.GetOutputSlots(
            (0, 0), "PM", new[] { legacyFirst, explicitFail, legacySecond });

        Assert.That(slots[0], Is.SameAs(explicitFail));
        Assert.That(slots[1], Is.SameAs(legacyFirst));
        Assert.That(slots[2], Is.SameAs(legacySecond));
    }

    [Test]
    public void FindFreeOutputIndex_WithGap_ReturnsLowestFreeSlot()
    {
        var existing = new[]
        {
            MakeConnector(0, PortSide.Bottom, 1, 0),
            MakeConnector(0, PortSide.Top, 2, 2)
        };

        var outputIndex = ConnectionRules.FindFreeOutputIndex((0, 0), "PM", existing);

        Assert.That(outputIndex, Is.EqualTo(1));
    }

    [Test]
    public void FindFreeOutputIndex_OnlySecondSplitterRoleUsed_ReturnsFirstSlot()
    {
        var existing = new[] { MakeConnector(0, PortSide.Bottom, 1, 1) };

        var outputIndex = ConnectionRules.FindFreeOutputIndex((0, 0), "SPL", existing);

        Assert.That(outputIndex, Is.EqualTo(0));
    }

    [Test]
    public void FindFreeOutputIndex_OnlySecondCompoundSplitterRoleUsed_ReturnsFirstSlot()
    {
        var existing = new[] { MakeConnector(0, PortSide.Bottom, 1, 1) };

        var outputIndex = ConnectionRules.FindFreeOutputIndex((0, 0), "CSP", existing);

        Assert.That(outputIndex, Is.EqualTo(0));
    }

    [Test]
    public void FindFreeOutputIndex_AllSlotsUsed_ReturnsUnspecified()
    {
        var existing = new[]
        {
            MakeConnector(0, PortSide.Right, 1, 0),
            MakeConnector(0, PortSide.Bottom, 2, 1)
        };

        var outputIndex = ConnectionRules.FindFreeOutputIndex((0, 0), "EF", existing);

        Assert.That(outputIndex, Is.EqualTo(Connector.UnspecifiedOutputIndex));
    }
}
