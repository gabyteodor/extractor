// File: AtomColliderTests.cs
// Purpose: Unit tests for the AC (Atom Collider) component.
// Spec: Section 4.2 - Production Components
// Part of: Elemental Synthesis - Game Specification

using NUnit.Framework;
using ElementalSynthesis.Core;

namespace ElementalSynthesis.Core.Tests;

[TestFixture]
public class AtomColliderTests
{
    [Test]
    public void Collide_SameNucleus_SumsEachSide()
    {
        var result = AtomColliderComponent.Collide(
            new Atom(1, 2, 3, 0, 7),
            new Atom(2, 1, 0, 4, 7));

        Assert.That(result, Is.Not.Null);
        Assert.That(result!.Top, Is.EqualTo(3));
        Assert.That(result.Right, Is.EqualTo(3));
        Assert.That(result.Bottom, Is.EqualTo(3));
        Assert.That(result.Left, Is.EqualTo(4));
    }

    [Test]
    public void Collide_SameNucleus_CapsEachSideAtFour()
    {
        var result = AtomColliderComponent.Collide(
            new Atom(3, 2, 4, 1, 5),
            new Atom(3, 4, 2, 2, 5));

        Assert.That(result!.Top, Is.EqualTo(4));
        Assert.That(result.Right, Is.EqualTo(4));
        Assert.That(result.Bottom, Is.EqualTo(4));
        Assert.That(result.Left, Is.EqualTo(3));
    }

    [Test]
    public void Collide_DifferentNucleus_ReturnsNull()
    {
        Assert.That(AtomColliderComponent.Collide(
            new Atom(1, 0, 0, 0, 3),
            new Atom(1, 0, 0, 0, 4)), Is.Null);
    }

    [Test]
    public void Collide_SameNucleus_KeepsNucleusNumber()
    {
        var result = AtomColliderComponent.Collide(
            new Atom(1, 0, 0, 0, 12),
            new Atom(0, 0, 0, 0, 12));

        Assert.That(result!.NucleusNumber, Is.EqualTo(12));
    }

    [Test]
    public void AtomCollider_Constructor_HasExpectedMetadata()
    {
        var collider = new AtomColliderComponent((0, 0));

        Assert.That(collider.TypeId, Is.EqualTo("AC"));
        Assert.That(collider.MaxConnectors, Is.EqualTo(3));
        Assert.That(collider.Inputs, Is.EqualTo((1, 1, 1, 1)));
        Assert.That(collider.Outputs, Is.EqualTo((1, 1, 1, 1)));
    }

    [Test]
    public void ProcessingTime_NoReduction_IsTenSeconds()
    {
        var collider = new AtomColliderComponent((0, 0));

        Assert.That(collider.ProcessingTimeSeconds, Is.EqualTo(10.0).Within(0.001));
    }

    [Test]
    public void ProcessingTime_MaxReduction_Is9Point01Seconds()
    {
        var collider = new AtomColliderComponent((0, 0))
        {
            TimeReductionLevel = AtomColliderComponent.MaximumTimeReductionLevel
        };

        Assert.That(collider.ProcessingTimeSeconds, Is.EqualTo(9.01).Within(0.001));
    }

    [Test]
    public void EnqueueInput_TwoMatchingAtoms_ProducesCollidedAtom()
    {
        var collider = new AtomColliderComponent((0, 0));
        collider.EnqueueInput(new Atom(1, 0, 2, 0, 4));
        collider.EnqueueInput(new Atom(0, 2, 0, 1, 4));
        collider.Update(10);

        Assert.That(collider.TryTakeOutput(out var output), Is.True);
        var atom = output!.Atoms[0].Atom;
        Assert.That(atom.NucleusNumber, Is.EqualTo(4));
        Assert.That(atom.Top, Is.EqualTo(1));
        Assert.That(atom.Right, Is.EqualTo(2));
        Assert.That(atom.Bottom, Is.EqualTo(2));
        Assert.That(atom.Left, Is.EqualTo(1));
    }

    [Test]
    public void EnqueueInput_DifferentNuclei_ProducesNoOutput()
    {
        var collider = new AtomColliderComponent((0, 0));
        collider.EnqueueInput(new Atom(1, 0, 0, 0, 4));
        collider.EnqueueInput(new Atom(1, 0, 0, 0, 5));
        collider.Update(10);

        Assert.That(collider.TryTakeOutput(out _), Is.False);
    }

    [Test]
    public void Update_BeforeProcessingTime_ProducesNoOutput()
    {
        var collider = new AtomColliderComponent((0, 0));
        collider.EnqueueInput(new Atom(1, 0, 0, 0, 4));
        collider.EnqueueInput(new Atom(1, 0, 0, 0, 4));

        collider.Update(9.9);

        Assert.That(collider.TryTakeOutput(out _), Is.False);
        Assert.That(collider.IsProcessing, Is.True);

        collider.Update(0.2);

        Assert.That(collider.TryTakeOutput(out _), Is.True);
    }

    [Test]
    public void TryTakeOutput_Empty_ReturnsFalse()
    {
        var collider = new AtomColliderComponent((0, 0));

        Assert.That(collider.TryTakeOutput(out var matter), Is.False);
        Assert.That(matter, Is.Null);
    }

    [Test]
    public void TechTree_AcTimeReduction_IsRepeatableUnlockedAndMax99()
    {
        var tree = new TechTree();
        var node = tree.GetNode("ac_time_reduction");

        Assert.That(node, Is.Not.Null);
        Assert.That(node!.IsRepeatable, Is.True);
        Assert.That(node.IsUnlocked, Is.True);
        Assert.That(node.MaxLevel, Is.EqualTo(99));
    }

    [Test]
    public void GameTick_ContainerFeedsCollider_StoresCollidedAtom()
    {
        var source = new MatterContainer((0, 0));
        source.TryAdd(new Compound(new Atom(1, 0, 0, 0, 5)));
        source.TryAdd(new Compound(new Atom(1, 0, 0, 0, 5)));
        var collider = new AtomColliderComponent((1, 0));
        var target = new MatterContainer((2, 0));
        var components = new Component[] { source, collider, target };
        var connectors = new[]
        {
            new Connector(source.Position, PortSide.Right, collider.Position, PortSide.Left,
                Array.Empty<(int X, int Y)>()),
            new Connector(collider.Position, PortSide.Right, target.Position, PortSide.Left,
                Array.Empty<(int X, int Y)>())
        };
        var tick = new GameTick(components, mediator: null, connectors);

        tick.Tick(12);

        Assert.That(target.Count, Is.EqualTo(1));
        var atom = target.Items[0].Atoms[0].Atom;
        Assert.That(atom.NucleusNumber, Is.EqualTo(5));
        Assert.That(atom.Top, Is.EqualTo(2));
    }

    [Test]
    public void GameSaveSerializer_RoundTrip_PreservesTimeReductionLevel()
    {
        var collider = new AtomColliderComponent((3, 4)) { TimeReductionLevel = 7 };

        var data = GameSaveSerializer.CaptureComponent(collider);
        var restored = GameSaveSerializer.RestoreComponent(data);

        Assert.That(restored, Is.InstanceOf<AtomColliderComponent>());
        Assert.That(((AtomColliderComponent)restored).TimeReductionLevel, Is.EqualTo(7));
    }

    [Test]
    public void ComponentCloner_CopiesTimeReductionLevel()
    {
        var collider = new AtomColliderComponent((0, 0)) { TimeReductionLevel = 5 };

        var copy = ComponentCloner.CreateFreshCopy(collider, (1, 1));

        Assert.That(copy, Is.InstanceOf<AtomColliderComponent>());
        Assert.That(((AtomColliderComponent)copy).TimeReductionLevel, Is.EqualTo(5));
    }
}
