// File: BlueprintRotationTests.cs
// Purpose: Unit tests for rotating a blueprint preview 90° clockwise.
// Part of: Elemental Synthesis - Game Specification

using System;
using NUnit.Framework;
using ElementalSynthesis.Core;

namespace ElementalSynthesis.Core.Tests;

[TestFixture]
public class BlueprintRotationTests
{
    private static Blueprint CreateBlueprint(
        BlueprintComponent[]? components = null,
        BlueprintConnector[]? connectors = null) =>
        new("Test", components, connectors);

    [Test]
    public void RotatedClockwise_ComponentOffsets_MapAroundBoundingBox()
    {
        var blueprint = CreateBlueprint(new[]
        {
            new BlueprintComponent(new ElectronEmitter((0, 0)), 0, 0),
            new BlueprintComponent(new AtomProducer((0, 0)), 1, 0),
            new BlueprintComponent(new AtomProducer((0, 0)), 0, 1)
        });

        var rotated = blueprint.RotatedClockwise();

        // 2×2 L-shape turned clockwise: (0,0)->(1,0), (1,0)->(1,1), (0,1)->(0,0).
        Assert.That(rotated.Components[0].OffsetX, Is.EqualTo(1));
        Assert.That(rotated.Components[0].OffsetY, Is.EqualTo(0));
        Assert.That(rotated.Components[1].OffsetX, Is.EqualTo(1));
        Assert.That(rotated.Components[1].OffsetY, Is.EqualTo(1));
        Assert.That(rotated.Components[2].OffsetX, Is.EqualTo(0));
        Assert.That(rotated.Components[2].OffsetY, Is.EqualTo(0));
    }

    [Test]
    public void RotatedClockwise_Template_RotatesPortsAndKeepsConfiguration()
    {
        var emitter = new ElectronEmitter((0, 0));
        emitter.Upgrade();
        emitter.Inputs = (1, 0, 0, 0);
        emitter.Outputs = (0, 1, 0, 0);
        var blueprint = CreateBlueprint(new[] { new BlueprintComponent(emitter, 0, 0) });

        var rotated = blueprint.RotatedClockwise();
        var template = (ElectronEmitter)rotated.Components[0].Template;

        Assert.That(template.Rotation, Is.EqualTo(90));
        Assert.That(template.UpgradeLevel, Is.EqualTo(2));
        Assert.That(template.Inputs, Is.EqualTo((0, 1, 0, 0)));
        Assert.That(template.Outputs, Is.EqualTo((0, 0, 1, 0)));
    }

    [Test]
    public void RotatedClockwise_Connector_EndpointsSidesAndCellsFollow()
    {
        var blueprint = CreateBlueprint(
            new[]
            {
                new BlueprintComponent(new ElectronEmitter((0, 0)), 0, 0),
                new BlueprintComponent(new AtomProducer((0, 0)), 0, 1)
            },
            new[]
            {
                new BlueprintConnector(
                    0, 0, PortSide.Right, 0, 1, PortSide.Left,
                    new[] { (0, 0), (1, 1), (-1, 2) }, 1)
            });

        var rotated = blueprint.RotatedClockwise();
        var connector = rotated.Connectors[0];

        Assert.That((connector.FromOffsetX, connector.FromOffsetY), Is.EqualTo((1, 0)));
        Assert.That(connector.FromSide, Is.EqualTo(PortSide.Bottom));
        Assert.That((connector.ToOffsetX, connector.ToOffsetY), Is.EqualTo((0, 0)));
        Assert.That(connector.ToSide, Is.EqualTo(PortSide.Top));
        Assert.That(connector.Cells, Is.EqualTo(new[] { (1, 0), (0, 1), (-1, -1) }));
        Assert.That(connector.OutputIndex, Is.EqualTo(1));
    }

    [Test]
    public void RotatedClockwise_FourTimes_ReturnsOriginalLayout()
    {
        var blueprint = CreateBlueprint(
            new[]
            {
                new BlueprintComponent(new ElectronEmitter((0, 0)), 0, 0),
                new BlueprintComponent(new AtomProducer((0, 0)), 2, 0),
                new BlueprintComponent(new AtomProducer((0, 0)), 1, 1)
            },
            new[] { new BlueprintConnector(0, 0, PortSide.Right, 2, 0, PortSide.Left) });

        var rotated = blueprint.RotatedClockwise(4);

        for (var i = 0; i < blueprint.Components.Count; i++)
        {
            Assert.That(rotated.Components[i].OffsetX, Is.EqualTo(blueprint.Components[i].OffsetX));
            Assert.That(rotated.Components[i].OffsetY, Is.EqualTo(blueprint.Components[i].OffsetY));
            Assert.That(rotated.Components[i].Template.Rotation, Is.EqualTo(blueprint.Components[i].Template.Rotation));
        }

        Assert.That(rotated.Connectors[0].FromSide, Is.EqualTo(blueprint.Connectors[0].FromSide));
        Assert.That(rotated.Connectors[0].ToSide, Is.EqualTo(blueprint.Connectors[0].ToSide));
    }

    [Test]
    public void RotatedClockwise_DoesNotMutateOriginalBlueprint()
    {
        var blueprint = CreateBlueprint(
            new[] { new BlueprintComponent(new ElectronEmitter((0, 0)), 1, 0) },
            new[] { new BlueprintConnector(0, 0, PortSide.Right, 1, 0, PortSide.Left) });

        _ = blueprint.RotatedClockwise();

        Assert.That(blueprint.Components[0].OffsetX, Is.EqualTo(1));
        Assert.That(blueprint.Components[0].Template.Rotation, Is.EqualTo(0));
        Assert.That(blueprint.Connectors[0].FromSide, Is.EqualTo(PortSide.Right));
    }

    [Test]
    public void RotatedClockwise_CoreStabilizer_KeepsOutputSideInSync()
    {
        var stabilizer = new CoreStabilizer((0, 0));
        stabilizer.SetOutputSide(PortSide.Top);
        var blueprint = CreateBlueprint(new[] { new BlueprintComponent(stabilizer, 0, 0) });

        var rotated = blueprint.RotatedClockwise();
        var template = (CoreStabilizer)rotated.Components[0].Template;

        Assert.That(template.OutputSide, Is.EqualTo(PortSide.Right));
        Assert.That(template.Outputs.Right, Is.EqualTo(1));
        Assert.That(template.Outputs.Top, Is.EqualTo(0));
    }
}
