// File: MatterContainerTests.cs
// Purpose: Tests matter container grouping of identical stored items.
// Spec: Section 8 - Storage
// Part of: Elemental Synthesis - Game Specification

using ElementalSynthesis.Core;
using NUnit.Framework;

namespace ElementalSynthesis.Core.Tests;

[TestFixture]
public class MatterContainerTests
{
    [Test]
    public void Container_GroupedItems_EmptyContainer_ReturnsNoGroups()
    {
        var container = new MatterContainer((0, 0));

        Assert.That(container.GroupedItems, Is.Empty);
    }

    [Test]
    public void Container_GroupedItems_SingleItem_ReturnsOneGroupWithCountOne()
    {
        var container = new MatterContainer((0, 0));
        container.TryAdd(new Compound(new Atom(1, 2, 3, 4, 17)));

        var groups = container.GroupedItems;

        Assert.That(groups, Has.Count.EqualTo(1));
        Assert.That(groups[0].Count, Is.EqualTo(1));
        Assert.That(groups[0].Representative.Atoms.Count, Is.EqualTo(1));
    }

    [Test]
    public void Container_GroupedItems_IdenticalAtoms_GroupedWithCount()
    {
        var container = new MatterContainer((0, 0));
        container.TryAdd(new Compound(new Atom(1, 2, 3, 4, 17)));
        container.TryAdd(new Compound(new Atom(1, 2, 3, 4, 17)));
        container.TryAdd(new Compound(new Atom(1, 2, 3, 4, 17)));

        var groups = container.GroupedItems;

        Assert.That(groups, Has.Count.EqualTo(1));
        Assert.That(groups[0].Count, Is.EqualTo(3));
    }

    [Test]
    public void Container_GroupedItems_DifferentAtoms_KeptSeparate()
    {
        var container = new MatterContainer((0, 0));
        container.TryAdd(new Compound(new Atom(1, 2, 3, 4, 17)));
        container.TryAdd(new Compound(new Atom(1, 2, 3, 4, 99)));

        var groups = container.GroupedItems;

        Assert.That(groups, Has.Count.EqualTo(2));
        Assert.That(groups[0].Count, Is.EqualTo(1));
        Assert.That(groups[1].Count, Is.EqualTo(1));
    }

    [Test]
    public void Container_GroupedItems_InterleavedDuplicates_AllGrouped()
    {
        var container = new MatterContainer((0, 0));
        container.TryAdd(new Compound(new Atom(1, 0, 0, 0, 7))); // A
        container.TryAdd(new Compound(new Atom(0, 0, 1, 0, 12))); // B
        container.TryAdd(new Compound(new Atom(1, 0, 0, 0, 7))); // A
        container.TryAdd(new Compound(new Atom(0, 0, 1, 0, 12))); // B
        container.TryAdd(new Compound(new Atom(1, 0, 0, 0, 7))); // A

        var groups = container.GroupedItems;

        Assert.That(groups, Has.Count.EqualTo(2));
        Assert.That(groups[0].Count, Is.EqualTo(3)); // A group first (oldest)
        Assert.That(groups[1].Count, Is.EqualTo(2)); // B group
    }

    [Test]
    public void Container_GroupedItems_MultiAtomCompounds_DuplicatesGrouped()
    {
        var container = new MatterContainer((0, 0));

        var compound = new Compound("*-*");
        compound.Atoms.Add(new PositionedAtom(new Atom(1, 0, 0, 0, 7), 0, 0));
        compound.Atoms.Add(new PositionedAtom(new Atom(0, 0, 1, 0, 12), 1, 0));
        compound.Bonds.Add(new CompoundBond((0, 0), (1, 0)));

        container.TryAdd(compound);
        container.TryAdd(DeepCopy(compound));

        var groups = container.GroupedItems;

        Assert.That(groups, Has.Count.EqualTo(1));
        Assert.That(groups[0].Count, Is.EqualTo(2));
    }

    [Test]
    public void Container_GroupedItems_BondDirectionDiffers_Grouped()
    {
        var container = new MatterContainer((0, 0));

        var first = new Compound("| |");
        first.Atoms.Add(new PositionedAtom(new Atom(1, 1, 1, 1, 7), 0, 0));
        first.Atoms.Add(new PositionedAtom(new Atom(1, 1, 1, 1, 7), 0, 1));
        first.Bonds.Add(new CompoundBond((0, 0), (0, 1), 1));

        var second = new Compound("| |");
        second.Atoms.Add(new PositionedAtom(new Atom(1, 1, 1, 1, 7), 0, 0));
        second.Atoms.Add(new PositionedAtom(new Atom(1, 1, 1, 1, 7), 0, 1));
        second.Bonds.Add(new CompoundBond((0, 1), (0, 0), 1));

        container.TryAdd(first);
        container.TryAdd(second);

        var groups = container.GroupedItems;

        Assert.That(groups, Has.Count.EqualTo(1));
        Assert.That(groups[0].Count, Is.EqualTo(2));
    }

    [Test]
    public void Container_GroupedItems_OrientationDiffers_KeptSeparate()
    {
        var container = new MatterContainer((0, 0));

        container.TryAdd(new Compound(new Atom(1, 0, 0, 0, 7)));
        container.TryAdd(new Compound(new Atom(0, 0, 0, 1, 7))); // rotated electrons

        var groups = container.GroupedItems;

        Assert.That(groups, Has.Count.EqualTo(2));
    }

    [Test]
    public void Container_GroupedItems_CountDoesNotExceedCapacity()
    {
        var container = new MatterContainer((0, 0), capacity: 3);
        container.TryAdd(new Compound(new Atom(1, 0, 0, 0, 7)));
        container.TryAdd(new Compound(new Atom(1, 0, 0, 0, 7)));
        container.TryAdd(new Compound(new Atom(1, 0, 0, 0, 7)));
        // Full now; a 4th identical item cannot be added

        var groups = container.GroupedItems;

        Assert.That(groups, Has.Count.EqualTo(1));
        Assert.That(groups[0].Count, Is.EqualTo(3));
        Assert.That(container.Count, Is.EqualTo(3));
    }

    [Test]
    public void Container_TryTake_ReturnsItemsInFifoOrder()
    {
        var container = new MatterContainer((0, 0));
        var first = new Compound(new Atom(1, 0, 0, 0, 7));
        var second = new Compound(new Atom(0, 0, 1, 0, 12));
        container.TryAdd(first);
        container.TryAdd(second);

        Assert.That(container.TryTake(out var taken1), Is.True);
        Assert.That(taken1, Is.SameAs(first));
        Assert.That(container.TryTake(out var taken2), Is.True);
        Assert.That(taken2, Is.SameAs(second));
        Assert.That(container.TryTake(out _), Is.False);
    }

    [Test]
    public void Container_SetCapacity_RaisesCapacityButNotBelowCount()
    {
        var container = new MatterContainer((0, 0), capacity: 2);
        container.TryAdd(new Compound(new Atom(1, 0, 0, 0, 7)));
        container.TryAdd(new Compound(new Atom(1, 0, 0, 0, 7)));

        container.SetCapacity(10);
        Assert.That(container.Capacity, Is.EqualTo(10));

        container.SetCapacity(1);
        Assert.That(container.Capacity, Is.EqualTo(2));
    }

    [Test]
    public void Container_Clear_EmptiesItemsAndReportsCount()
    {
        var container = new MatterContainer((0, 0), capacity: 3);
        container.TryAdd(new Compound(new Atom(1, 0, 0, 0, 7)));
        container.TryAdd(new Compound(new Atom(0, 0, 1, 0, 12)));
        container.TryAdd(new Compound(new Atom(1, 0, 0, 0, 7)));

        var purged = container.Clear();

        Assert.Multiple(() =>
        {
            Assert.That(purged, Is.EqualTo(3));
            Assert.That(container.Count, Is.Zero);
            Assert.That(container.Items, Is.Empty);
            Assert.That(container.IsFull, Is.False);
        });
    }

    [Test]
    public void Container_Clear_FullContainer_ResetsWaitingOutputState()
    {
        var container = new MatterContainer((0, 0), capacity: 1);
        container.TryAdd(new Compound(new Atom(4, 0, 0, 0, 5)));
        Assert.That(container.TryAdd(new Compound(new Atom(1, 0, 0, 0, 7))), Is.False);
        Assert.That(container.State, Is.EqualTo(ComponentState.WaitingOutput));

        container.Clear();

        Assert.That(container.State, Is.EqualTo(ComponentState.Idle));
    }

    private static Compound DeepCopy(Compound source)
    {
        var copy = new Compound(source.Notation);
        foreach (var atom in source.Atoms)
        {
            copy.Atoms.Add(new PositionedAtom(
                new Atom(atom.Atom.Top, atom.Atom.Right, atom.Atom.Bottom, atom.Atom.Left, atom.Atom.NucleusNumber),
                atom.X, atom.Y));
        }
        foreach (var bond in source.Bonds)
        {
            copy.Bonds.Add(new CompoundBond(bond.From, bond.To));
        }
        return copy;
    }
}
