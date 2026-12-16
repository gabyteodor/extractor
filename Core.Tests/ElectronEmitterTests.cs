// File: ElectronEmitterTests.cs
// Purpose: Unit tests for the ElectronEmitter (EE) component.
// Spec: Section 4.2 - Production Components
// Part of: Elemental Synthesis - Game Specification

using NUnit.Framework;
using ElementalSynthesis.Core;

namespace ElementalSynthesis.Core.Tests;

[TestFixture]
public class ElectronEmitterTests
{
    [Test]
    public void ElectronEmitter_TypeId_IsEE()
    {
        var ee = new ElectronEmitter((0, 0));
        Assert.That(ee.TypeId, Is.EqualTo("EE"));
    }

    [Test]
    public void ElectronEmitter_Tier_IsOne()
    {
        var ee = new ElectronEmitter((0, 0));
        Assert.That(ee.Tier, Is.EqualTo(1));
    }

    [Test]
    public void ElectronEmitter_Outputs_AreOnePerSide()
    {
        var ee = new ElectronEmitter((0, 0));

        Assert.That(ee.Outputs.Top, Is.EqualTo(1));
        Assert.That(ee.Outputs.Right, Is.EqualTo(1));
        Assert.That(ee.Outputs.Bottom, Is.EqualTo(1));
        Assert.That(ee.Outputs.Left, Is.EqualTo(1));
    }

    [Test]
    public void ElectronEmitter_ProductionRate_DefaultsToOne()
    {
        var ee = new ElectronEmitter((0, 0));
        Assert.That(ee.ProductionRate, Is.EqualTo(1.0));
    }

    [Test]
    public void ElectronEmitter_Update_SetsStateToProcessing()
    {
        var ee = new ElectronEmitter((0, 0));
        ee.Update(1.0);

        Assert.That(ee.State, Is.EqualTo(ComponentState.Processing));
    }

    [Test]
    public void ElectronEmitter_Position_IsSetCorrectly()
    {
        var ee = new ElectronEmitter((5, 10));
        Assert.That(ee.Position.X, Is.EqualTo(5));
        Assert.That(ee.Position.Y, Is.EqualTo(10));
    }
}
