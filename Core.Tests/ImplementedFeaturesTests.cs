using NUnit.Framework;
using ElementalSynthesis.Core;

namespace ElementalSynthesis.Core.Tests;

public class ImplementedFeaturesTests
{
    [Test]
    public void AtomAccelerator_ProcessingTime_FloorsAtMinimum()
    {
        var aa = new AtomAcceleratorComponent((0, 0));
        aa.TimeReductionLevel = 99;
        Assert.That(aa.ProcessingTimeSeconds, Is.EqualTo(9.01).Within(0.001));
    }

    [Test]
    public void AtomAccelerator_TwoSameTypeAtoms_ProducesOutput()
    {
        var aa = new AtomAcceleratorComponent((0, 0));
        aa.EnqueueInput(new Compound(new Atom(1, 2, 3, 4, 5)));
        aa.EnqueueInput(new Compound(new Atom(4, 3, 2, 1, 5)));
        aa.Update(10);

        Assert.That(aa.TryTakeOutput(out var output), Is.True);
        Assert.That(output, Is.Not.Null);
        Assert.That(output!.Atoms[0].Atom.NucleusNumber, Is.InRange(5, 10));
        Assert.That(output.Atoms[0].Atom.Top, Is.EqualTo(1));
    }

    [Test]
    public void AtomAccelerator_DifferentTypes_ProducesNoOutput()
    {
        var aa = new AtomAcceleratorComponent((0, 0));
        aa.EnqueueInput(new Compound(new Atom(1, 2, 3, 4, 5)));
        aa.EnqueueInput(new Compound(new Atom(4, 3, 2, 1, 10)));
        aa.Update(10);

        Assert.That(aa.TryTakeOutput(out _), Is.False);
    }

    [Test]
    public void Rotator_Clockwise_TransformsElectrons()
    {
        var rotator = new RotatorComponent((0, 0));
        rotator.EnqueueInput(new Compound(new Atom(1, 2, 3, 4, 7)));
        rotator.Update(0);

        Assert.That(rotator.TryTakeOutput(out var output), Is.True);
        var atom = output!.Atoms[0].Atom;
        Assert.That(atom.Top, Is.EqualTo(2));
        Assert.That(atom.Right, Is.EqualTo(3));
        Assert.That(atom.Bottom, Is.EqualTo(4));
        Assert.That(atom.Left, Is.EqualTo(1));
        Assert.That(rotator.LastTransformed, Is.Not.Null);
        Assert.That(rotator.LastProcessed, Is.Not.Null);
        Assert.That(rotator.LastProcessedAt, Is.Not.Null);
    }

    [Test]
    public void Rotator_CounterClockwise_TransformsElectrons()
    {
        var rotator = new RotatorComponent((0, 0)) { Clockwise = false };
        rotator.EnqueueInput(new Compound(new Atom(1, 2, 3, 4, 7)));
        rotator.Update(0);

        Assert.That(rotator.TryTakeOutput(out var output), Is.True);
        var atom = output!.Atoms[0].Atom;
        Assert.That(atom.Top, Is.EqualTo(4));
        Assert.That(atom.Right, Is.EqualTo(1));
        Assert.That(atom.Bottom, Is.EqualTo(2));
        Assert.That(atom.Left, Is.EqualTo(3));
    }

    [Test]
    public void Mirror_SwapsBothPairs()
    {
        var mirror = new MirrorComponent((0, 0));
        mirror.EnqueueInput(new Compound(new Atom(1, 2, 3, 4, 7)));
        mirror.Update(0);

        Assert.That(mirror.TryTakeOutput(out var output), Is.True);
        var atom = output!.Atoms[0].Atom;
        Assert.That(atom.Top, Is.EqualTo(3));
        Assert.That(atom.Right, Is.EqualTo(4));
        Assert.That(atom.Bottom, Is.EqualTo(1));
        Assert.That(atom.Left, Is.EqualTo(2));
    }

    [Test]
    public void Reverser_FullyReversesElectrons()
    {
        var reverser = new ReverserComponent((0, 0));
        reverser.EnqueueInput(new Compound(new Atom(1, 2, 3, 4, 7)));
        reverser.Update(0);

        Assert.That(reverser.TryTakeOutput(out var output), Is.True);
        var atom = output!.Atoms[0].Atom;
        Assert.That(atom.Top, Is.EqualTo(4));
        Assert.That(atom.Right, Is.EqualTo(3));
        Assert.That(atom.Bottom, Is.EqualTo(2));
        Assert.That(atom.Left, Is.EqualTo(1));
    }

    [Test]
    public void TechTree_AaTimeReduction_IsRepeatableAndUnlocked()
    {
        var tree = new TechTree();
        var node = tree.GetNode("aa_time_reduction");
        Assert.That(node, Is.Not.Null);
        Assert.That(node!.IsRepeatable, Is.True);
        Assert.That(node.IsUnlocked, Is.True);
    }


}
