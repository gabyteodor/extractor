// File: CoreStabilizerTests.cs
// Purpose: Unit tests for the CoreStabilizer (CS) component.
// Spec: Section 4.2 - Production Components
// Part of: Elemental Synthesis - Game Specification

using NUnit.Framework;
using ElementalSynthesis.Core;

namespace ElementalSynthesis.Core.Tests;

[TestFixture]
public class CoreStabilizerTests
{
    [Test]
    public void CoreStabilizer_TypeId_IsCS()
    {
        var cs = new CoreStabilizer((0, 0));
        Assert.That(cs.TypeId, Is.EqualTo("CS"));
    }

    [Test]
    public void CoreStabilizer_Tier_IsTwo()
    {
        var cs = new CoreStabilizer((0, 0));
        Assert.That(cs.Tier, Is.EqualTo(2));
    }

    [Test]
    public void CoreStabilizer_ElementType_DefaultsToOne()
    {
        var cs = new CoreStabilizer((0, 0));
        Assert.That(cs.ElementType, Is.EqualTo(1));
    }

    [Test]
    public void CoreStabilizer_Outputs_AreSingleTopByDefault()
    {
        var cs = new CoreStabilizer((0, 0));

        Assert.That(cs.OutputSide, Is.EqualTo(PortSide.Top));
        Assert.That(cs.Outputs.Top, Is.EqualTo(1));
        Assert.That(cs.Outputs.Right, Is.EqualTo(0));
        Assert.That(cs.Outputs.Bottom, Is.EqualTo(0));
        Assert.That(cs.Outputs.Left, Is.EqualTo(0));
        Assert.That(cs.MaxConnectors, Is.EqualTo(1));
    }

    [Test]
    public void CoreStabilizer_SetOutputSide_MovesSinglePort()
    {
        var cs = new CoreStabilizer((0, 0));

        cs.SetOutputSide(PortSide.Left);

        Assert.That(cs.OutputSide, Is.EqualTo(PortSide.Left));
        Assert.That(cs.Outputs.Top, Is.EqualTo(0));
        Assert.That(cs.Outputs.Right, Is.EqualTo(0));
        Assert.That(cs.Outputs.Bottom, Is.EqualTo(0));
        Assert.That(cs.Outputs.Left, Is.EqualTo(1));
    }

    [Test]
    public void CoreStabilizer_SelectableOutputs_WithoutConnector_ExposesAllSides()
    {
        var cs = new CoreStabilizer((0, 0));

        Assert.That(cs.SelectableOutputs(hasConnector: false), Is.EqualTo((1, 1, 1, 1)));
    }

    [Test]
    public void CoreStabilizer_SelectableOutputs_WithConnector_KeepsConfiguredSide()
    {
        var cs = new CoreStabilizer((0, 0));
        cs.SetOutputSide(PortSide.Left);

        Assert.That(cs.SelectableOutputs(hasConnector: true), Is.EqualTo((0, 0, 0, 1)));
    }

    [Test]
    public void CoreStabilizer_Produce_EmitsOnlyNucleusNumber()
    {
        var stabilizer = new CoreStabilizer((0, 0));

        var produced = stabilizer.Produce(1, new[] { PortSide.Top });
        var taken = stabilizer.TryTakeNucleus(PortSide.Top, out var nucleusNumber);

        Assert.That(produced, Is.EqualTo(1));
        Assert.That(taken, Is.True);
        Assert.That(nucleusNumber, Is.EqualTo(1));
        Assert.That(stabilizer.BufferedNuclei, Is.EqualTo(0));
    }

    [Test]
    public void CoreStabilizer_Update_SetsStateToProcessing()
    {
        var cs = new CoreStabilizer((0, 0));
        cs.Update(1.0);

        Assert.That(cs.State, Is.EqualTo(ComponentState.Processing));
    }
}
