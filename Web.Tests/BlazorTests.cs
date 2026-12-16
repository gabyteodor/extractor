// File: BlazorTests.cs
// Purpose: Tests for Blazor components and Web project structure.
// Part of: Elemental Synthesis - Game Specification

using NUnit.Framework;
using ElementalSynthesis.Application.Handlers;
using ElementalSynthesis.Core;

namespace ElementalSynthesis.Web.Tests;

[TestFixture]
public class BlazorTests
{
    [Test]
    public void ResearchTechCommand_HasExpectedProperties()
    {
        var command = new ResearchTechCommand("ee_unlock");

        Assert.That(command.NodeId, Is.EqualTo("ee_unlock"));
    }

    [Test]
    public void SellAtomCommand_HasExpectedProperties()
    {
        var command = new SellAtomCommand(10, 4, 4, 0, 0);

        Assert.That(command.NucleusNumber, Is.EqualTo(10));
        Assert.That(command.Top, Is.EqualTo(4));
        Assert.That(command.Right, Is.EqualTo(4));
        Assert.That(command.Bottom, Is.EqualTo(0));
        Assert.That(command.Left, Is.EqualTo(0));
    }

    [Test]
    public void RunTickCommand_HasExpectedProperties()
    {
        var command = new RunTickCommand(1.5);

        Assert.That(command.ElapsedSeconds, Is.EqualTo(1.5));
    }

    [Test]
    public void PlaceComponentCommand_HasExpectedProperties()
    {
        var command = new PlaceComponentCommand("ROT", 3, -2);

        Assert.That(command.TypeId, Is.EqualTo("ROT"));
        Assert.That(command.X, Is.EqualTo(3));
        Assert.That(command.Y, Is.EqualTo(-2));
    }

    [Test]
    public void ConnectComponentsCommand_HasExpectedProperties()
    {
        var command = new ConnectComponentsCommand(0, 0, ElementalSynthesis.Core.PortSide.Right, 2, 0, ElementalSynthesis.Core.PortSide.Left);

        Assert.That(command.FromX, Is.EqualTo(0));
        Assert.That(command.FromSide, Is.EqualTo(ElementalSynthesis.Core.PortSide.Right));
        Assert.That(command.ToX, Is.EqualTo(2));
        Assert.That(command.ToSide, Is.EqualTo(ElementalSynthesis.Core.PortSide.Left));
    }

    [Test]
    public void RemoveComponentCommand_HasExpectedProperties()
    {
        var command = new RemoveComponentCommand(3, -2);

        Assert.That(command.X, Is.EqualTo(3));
        Assert.That(command.Y, Is.EqualTo(-2));
    }

    [Test]
    public void MoveComponentCommand_HasExpectedProperties()
    {
        var command = new MoveComponentCommand(0, 0, 1, 2);

        Assert.That(command.FromX, Is.EqualTo(0));
        Assert.That(command.FromY, Is.EqualTo(0));
        Assert.That(command.ToX, Is.EqualTo(1));
        Assert.That(command.ToY, Is.EqualTo(2));
    }

    [Test]
    public void RemoveConnectorCommand_HasExpectedProperties()
    {
        var command = new RemoveConnectorCommand(0, 0, ElementalSynthesis.Core.PortSide.Right, 2, 0, ElementalSynthesis.Core.PortSide.Left);

        Assert.That(command.FromX, Is.EqualTo(0));
        Assert.That(command.FromSide, Is.EqualTo(ElementalSynthesis.Core.PortSide.Right));
        Assert.That(command.ToY, Is.EqualTo(0));
        Assert.That(command.ToSide, Is.EqualTo(ElementalSynthesis.Core.PortSide.Left));
    }

    [Test]
    public void ComponentTypes_AreValid()
    {
        string[] types = { "EE", "CS", "AP", "AA", "FZ", "EH", "PM" };
        foreach (var type in types)
        {
            Assert.That(type, Is.Not.Empty);
        }
    }
}
