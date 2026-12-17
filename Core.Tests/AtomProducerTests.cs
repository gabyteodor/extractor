// File: AtomProducerTests.cs
// Purpose: Unit tests for deterministic AP recipes and buffering.
// Part of: Elemental Synthesis - Game Specification

using NUnit.Framework;
using ElementalSynthesis.Core;

namespace ElementalSynthesis.Core.Tests;

[TestFixture]
public class AtomProducerTests
{
    [Test]
    public void AtomProducer_TypeAndTier_AreStable()
    {
        var producer = new AtomProducer((0, 0));

        Assert.That(producer.TypeId, Is.EqualTo("AP"));
        Assert.That(producer.Tier, Is.EqualTo(3));
        Assert.That(producer.ElectronsPerAtom, Is.EqualTo(1));
    }

    [Test]
    public void AtomProducer_Process_WithoutInputs_ReturnsFalse()
    {
        var producer = new AtomProducer((0, 0));

        Assert.That(producer.Process(1.0), Is.False);
        Assert.That(producer.WaitingReason, Is.EqualTo("Need nucleus"));
    }

    [Test]
    public void AtomProducer_Produce_ReservesInputsUntilCycleCompletes()
    {
        var producer = new AtomProducer((0, 0));
        producer.TryAddNucleus(1);
        producer.TryAddElectron();

        Assert.That(producer.Produce(0.5), Is.EqualTo(0));
        Assert.That(producer.NucleusBuffer, Is.EqualTo(0));
        Assert.That(producer.ElectronBuffer, Is.EqualTo(0));
        Assert.That(producer.CycleProgress, Is.EqualTo(0.5).Within(0.001));
        Assert.That(producer.Produce(0.5), Is.EqualTo(1));

        var matter = producer.TakeOutput();
        Assert.That(matter, Is.Not.Null);
        Assert.That(matter!.Atoms, Has.Count.EqualTo(1));
        AssertAtom(matter.Atoms[0].Atom, 1, 1, 0, 0, 0);
    }

    [Test]
    public void AtomProducer_ConfigureAboveEmitterLimit_ReturnsFalse()
    {
        var producer = new AtomProducer((0, 0));

        Assert.That(producer.TryConfigureElectrons(2), Is.False);
        producer.SetMaximumElectronsPerAtom(4);
        Assert.That(producer.TryConfigureElectrons(4), Is.True);
        Assert.That(producer.ElectronsPerAtom, Is.EqualTo(4));
    }

    [Test]
    public void AtomProducer_FiveElectrons_FillsFirstSideThenNext()
    {
        var producer = new AtomProducer((0, 0));
        producer.SetMaximumElectronsPerAtom(8);
        producer.TryConfigureElectrons(5);
        producer.TryAddNucleus(7);
        for (var index = 0; index < 5; index++) producer.TryAddElectron();

        producer.Produce(1);
        var atom = producer.TakeOutput()!.Atoms[0].Atom;

        AssertAtom(atom, 7, 4, 1, 0, 0);
    }

    [Test]
    public void AtomPattern_Rotation_StartsAtRotatedSide()
    {
        var atom = AtomPattern.Create(1, 5, 90);

        AssertAtom(atom, 1, 0, 4, 1, 0);
    }

    private static void AssertAtom(Atom atom, int nucleus, int top, int right, int bottom, int left)
    {
        Assert.That(atom.NucleusNumber, Is.EqualTo(nucleus));
        Assert.That((atom.Top, atom.Right, atom.Bottom, atom.Left), Is.EqualTo((top, right, bottom, left)));
    }
}
