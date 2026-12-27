// File: SplitterTests.cs
// Purpose: Unit tests for the SPL (Splitter) routing component.
// Spec: Section 4.11 - Splitter (SPL)
// Part of: Elemental Synthesis - Game Specification

using NUnit.Framework;
using ElementalSynthesis.Core;

namespace ElementalSynthesis.Core.Tests;

[TestFixture]
public class SplitterTests
{
    [Test]
    public void Splitter_EnqueueInput_AlternatesBetweenOutputs()
    {
        var splitter = new SplitterComponent((0, 0));

        splitter.EnqueueInput(Item(1));
        splitter.EnqueueInput(Item(2));

        Assert.That(splitter.OutputCountAt(0), Is.EqualTo(1));
        Assert.That(splitter.OutputCountAt(1), Is.EqualTo(1));
    }

    [Test]
    public void Splitter_TryTakeOutput_ReturnsItemsInOrder()
    {
        var splitter = new SplitterComponent((0, 0));
        splitter.EnqueueInput(Item(1));
        splitter.EnqueueInput(Item(2));

        Assert.That(splitter.TryTakeOutput(0, out var first), Is.True);
        Assert.That(splitter.TryTakeOutput(1, out var second), Is.True);

        Assert.That(first!.Atoms[0].Atom.NucleusNumber, Is.EqualTo(1));
        Assert.That(second!.Atoms[0].Atom.NucleusNumber, Is.EqualTo(2));
    }

    [Test]
    public void Splitter_TryTakeOutput_InvalidIndex_ReturnsFalse()
    {
        var splitter = new SplitterComponent((0, 0));
        splitter.EnqueueInput(Item(1));

        var taken = splitter.TryTakeOutput(2, out var matter);

        Assert.That(taken, Is.False);
        Assert.That(matter, Is.Null);
    }

    [Test]
    public void Splitter_EnqueueInput_FallsBackWhenPreferredOutputIsFull()
    {
        var splitter = new SplitterComponent((0, 0));
        for (var i = 0; i < SplitterComponent.OutputCapacity * 2; i++)
            splitter.EnqueueInput(Item(i));
        for (var i = 0; i < 10; i++)
            splitter.TryTakeOutput(0, out _);

        for (var i = 0; i < 4; i++)
            splitter.EnqueueInput(Item(100 + i));

        Assert.That(splitter.OutputCountAt(0), Is.EqualTo(SplitterComponent.OutputCapacity - 10 + 4));
        Assert.That(splitter.OutputCountAt(1), Is.EqualTo(SplitterComponent.OutputCapacity));
        Assert.That(splitter.InputCount, Is.EqualTo(0));
    }

    [Test]
    public void Splitter_EnqueueInput_BothOutputsFull_KeepsItemOnInput()
    {
        var splitter = new SplitterComponent((0, 0));
        for (var i = 0; i < SplitterComponent.OutputCapacity * 2; i++)
            splitter.EnqueueInput(Item(i));

        splitter.EnqueueInput(Item(99));

        Assert.That(splitter.InputCount, Is.EqualTo(1));
    }

    [Test]
    public void Splitter_HasInputRoom_FalseWhenInputIsFull()
    {
        var splitter = new SplitterComponent((0, 0));
        for (var i = 0; i < SplitterComponent.OutputCapacity * 2; i++)
            splitter.EnqueueInput(Item(i));
        for (var i = 0; i < SplitterComponent.InputCapacity; i++)
            splitter.EnqueueInput(Item(100 + i));

        Assert.That(splitter.HasInputRoom, Is.False);
    }

    [Test]
    public void Splitter_EnqueueInput_PreferredTargetBlocked_UsesOtherOutput()
    {
        var splitter = new SplitterComponent((0, 0));

        splitter.EnqueueInput(Item(1), (outputIndex, _) => outputIndex == 1);

        Assert.That(splitter.OutputCountAt(0), Is.EqualTo(0));
        Assert.That(splitter.OutputCountAt(1), Is.EqualTo(1));
        Assert.That(splitter.InputCount, Is.EqualTo(0));
    }

    [Test]
    public void Splitter_Update_TargetBecomesAvailable_DistributesWaitingInput()
    {
        var splitter = new SplitterComponent((0, 0));
        splitter.EnqueueInput(Item(1), (_, _) => false);

        Assert.That(splitter.InputCount, Is.EqualTo(1));
        Assert.That(splitter.OutputCount, Is.EqualTo(0));

        splitter.Update(0, (outputIndex, _) => outputIndex == 0);

        Assert.That(splitter.InputCount, Is.EqualTo(0));
        Assert.That(splitter.OutputCountAt(0), Is.EqualTo(1));
        Assert.That(splitter.OutputCountAt(1), Is.EqualTo(0));
    }

    [Test]
    public void Splitter_TryPeekOutput_DoesNotRemoveItem()
    {
        var splitter = new SplitterComponent((0, 0));
        splitter.EnqueueInput(Item(7));

        Assert.That(splitter.TryPeekOutput(0, out var matter), Is.True);
        Assert.That(matter!.Atoms[0].Atom.NucleusNumber, Is.EqualTo(7));
        Assert.That(splitter.OutputCountAt(0), Is.EqualTo(1));
    }

    private static Compound Item(int nucleus) => new(new Atom(0, 0, 0, 0, nucleus));
}
