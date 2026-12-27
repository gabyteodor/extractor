// File: CompoundEnricherTests.cs
// Purpose: Unit tests for the CE (Compound Enricher) component.
// Spec: Section 4.4 - Enhancer Components
// Part of: Elemental Synthesis - Game Specification

using NUnit.Framework;
using ElementalSynthesis.Core;

namespace ElementalSynthesis.Core.Tests;

[TestFixture]
public class CompoundEnricherTests
{
    [Test]
    public void CompoundEnricher_Constructor_HasExpectedMetadata()
    {
        var enricher = new CompoundEnricher((0, 0));

        Assert.That(enricher.TypeId, Is.EqualTo("CE"));
        Assert.That(enricher.MaxConnectors, Is.EqualTo(2));
        Assert.That(enricher.State, Is.EqualTo(ComponentState.Idle));
        Assert.That(enricher.SuccessChancePercent, Is.EqualTo(50));
    }

    [Test]
    public void SuccessChancePercent_MaxLevel_Is95()
    {
        var enricher = new CompoundEnricher((0, 0))
        {
            SuccessChanceLevel = CompoundEnricher.MaximumSuccessChanceLevel
        };

        Assert.That(enricher.SuccessChancePercent, Is.EqualTo(95));
    }

    [Test]
    public void SuccessChancePercent_AboveMaxLevel_IsClampedTo95()
    {
        var enricher = new CompoundEnricher((0, 0)) { SuccessChanceLevel = 100 };

        Assert.That(enricher.SuccessChancePercent, Is.EqualTo(95));
    }

    [Test]
    public void ProcessingTime_NoReduction_IsTenSeconds()
    {
        var enricher = new CompoundEnricher((0, 0));

        Assert.That(enricher.ProcessingTimeSeconds, Is.EqualTo(10.0).Within(0.001));
    }

    [Test]
    public void ProcessingTime_MaxReduction_IsOneSecond()
    {
        var enricher = new CompoundEnricher((0, 0))
        {
            TimeReductionLevel = CompoundEnricher.MaximumTimeReductionLevel
        };

        Assert.That(enricher.ProcessingTimeSeconds, Is.EqualTo(1.0).Within(0.001));
    }

    [Test]
    public void FindZeroSides_CountsEveryEmptyArea()
    {
        var compound = CompoundOf((new Atom(0, 1, 0, 2, 5), 0, 0));

        var sides = CompoundEnricher.FindZeroSides(compound);

        Assert.That(sides, Is.EqualTo(new[] { (0, "Top"), (0, "Bottom") }));
    }

    [Test]
    public void FindZeroSides_MultipleAtoms_ReportsAtomIndex()
    {
        var compound = CompoundOf(
            (new Atom(1, 1, 1, 1, 5), 0, 0),
            (new Atom(0, 0, 0, 0, 6), 1, 0));

        var sides = CompoundEnricher.FindZeroSides(compound);

        Assert.That(sides.Count, Is.EqualTo(4));
        Assert.That(sides[0], Is.EqualTo((1, "Top")));
        Assert.That(sides[3], Is.EqualTo((1, "Left")));
    }

    [Test]
    public void Enrich_FailedRoll_ReturnsNull()
    {
        var compound = CompoundOf((new Atom(0, 0, 0, 0, 5), 0, 0));

        Assert.That(CompoundEnricher.Enrich(compound, 0, 2, succeeds: false), Is.Null);
    }

    [Test]
    public void Enrich_NoZeroSides_ReturnsUnchangedCopy()
    {
        var compound = CompoundOf((new Atom(1, 2, 3, 4, 5), 0, 0));

        var result = CompoundEnricher.Enrich(compound, 0, 2, succeeds: true);

        Assert.That(result, Is.Not.Null);
        Assert.That(result, Is.Not.SameAs(compound));
        Assert.That(result!.Atoms[0].Atom.Top, Is.EqualTo(1));
        Assert.That(result.Atoms[0].Atom.Left, Is.EqualTo(4));
    }

    [Test]
    public void Enrich_Success_AddsElectronsToChosenSide()
    {
        var compound = CompoundOf((new Atom(0, 1, 0, 2, 5), 0, 0));

        var result = CompoundEnricher.Enrich(compound, 0, 3, succeeds: true);

        Assert.That(result!.Atoms[0].Atom.Top, Is.EqualTo(3));
        Assert.That(result.Atoms[0].Atom.Right, Is.EqualTo(1));
        Assert.That(compound.Atoms[0].Atom.Top, Is.EqualTo(0));
    }

    [Test]
    public void Enrich_IndexOutOfRange_WrapsAround()
    {
        var compound = CompoundOf((new Atom(0, 1, 0, 2, 5), 0, 0));

        var result = CompoundEnricher.Enrich(compound, 5, 1, succeeds: true);

        // 5 wraps to index 1: the Bottom side.
        Assert.That(result!.Atoms[0].Atom.Bottom, Is.EqualTo(1));
        Assert.That(result.Atoms[0].Atom.Top, Is.EqualTo(0));
    }

    [Test]
    public void Enrich_ElectronsAboveFour_AreClamped()
    {
        var compound = CompoundOf((new Atom(0, 0, 0, 0, 5), 0, 0));

        var result = CompoundEnricher.Enrich(compound, 0, 9, succeeds: true);

        Assert.That(result!.Atoms[0].Atom.Top, Is.EqualTo(4));
    }

    [Test]
    public void Update_BeforeProcessingTime_ProducesNoOutput()
    {
        var enricher = new CompoundEnricher((0, 0));
        enricher.EnqueueInput(CompoundOf((new Atom(0, 1, 0, 2, 5), 0, 0)));

        enricher.Update(CompoundEnricher.BaseProcessingTimeSeconds - 0.1);

        Assert.That(enricher.TryTakeOutput(out _), Is.False);
        Assert.That(enricher.PendingCount, Is.EqualTo(1));
    }

    [Test]
    public void Update_NoZeroSides_PassesCompoundThroughUnchanged()
    {
        var enricher = new CompoundEnricher((0, 0));
        enricher.EnqueueInput(CompoundOf((new Atom(1, 2, 3, 4, 5), 0, 0)));

        enricher.Update(CompoundEnricher.BaseProcessingTimeSeconds);

        Assert.That(enricher.TryTakeOutput(out var output), Is.True);
        Assert.That(output!.Atoms[0].Atom.Top, Is.EqualTo(1));
        Assert.That(enricher.TryTakeOutput(out _), Is.False);
    }

    [Test]
    public void TryTakeOutput_Empty_ReturnsFalse()
    {
        var enricher = new CompoundEnricher((0, 0));

        Assert.That(enricher.TryTakeOutput(out var matter), Is.False);
        Assert.That(matter, Is.Null);
    }

    [Test]
    public void TechTree_CeSuccess_IsRepeatableUnlockedAndMax45()
    {
        var tree = new TechTree();
        var node = tree.GetNode("ce_success");

        Assert.That(node, Is.Not.Null);
        Assert.That(node!.IsRepeatable, Is.True);
        Assert.That(node.IsUnlocked, Is.True);
        Assert.That(node.MaxLevel, Is.EqualTo(45));
    }

    [Test]
    public void GameTick_CompoundEnricher_ProcessesAndRoutesCompound()
    {
        var source = new MatterContainer((0, 0));
        source.TryAdd(CompoundOf(
            (new Atom(1, 2, 3, 4, 5), 0, 0),
            (new Atom(1, 1, 1, 1, 6), 1, 0)));
        var enricher = new CompoundEnricher((1, 0));
        var target = new MatterContainer((2, 0));
        var components = new Component[] { source, enricher, target };
        var connectors = new[]
        {
            new Connector(source.Position, PortSide.Right, enricher.Position, PortSide.Left,
                Array.Empty<(int X, int Y)>()),
            new Connector(enricher.Position, PortSide.Right, target.Position, PortSide.Left,
                Array.Empty<(int X, int Y)>())
        };
        var tick = new GameTick(components, mediator: null, connectors);

        tick.Tick(CompoundEnricher.BaseProcessingTimeSeconds + 1);

        Assert.That(target.Count, Is.EqualTo(1));
        Assert.That(target.Items[0].Atoms[0].Atom.Top, Is.EqualTo(1));
    }

    [Test]
    public void GameSaveSerializer_RoundTrip_PreservesTimeReductionLevel()
    {
        var enricher = new CompoundEnricher((3, 4)) { TimeReductionLevel = 7 };

        var data = GameSaveSerializer.CaptureComponent(enricher);
        var restored = GameSaveSerializer.RestoreComponent(data);

        Assert.That(restored, Is.InstanceOf<CompoundEnricher>());
        Assert.That(((CompoundEnricher)restored).TimeReductionLevel, Is.EqualTo(7));
    }

    [Test]
    public void ComponentCloner_CopiesTimeReductionLevel()
    {
        var enricher = new CompoundEnricher((0, 0)) { TimeReductionLevel = 5 };

        var copy = ComponentCloner.CreateFreshCopy(enricher, (9, 9));

        Assert.That(copy, Is.InstanceOf<CompoundEnricher>());
        Assert.That(((CompoundEnricher)copy).TimeReductionLevel, Is.EqualTo(5));
    }

    private static Compound CompoundOf(params (Atom Atom, int X, int Y)[] atoms)
    {
        var compound = new Compound("*");
        foreach (var (atom, x, y) in atoms)
        {
            compound.Atoms.Add(new PositionedAtom(atom, x, y));
        }
        return compound;
    }
}
