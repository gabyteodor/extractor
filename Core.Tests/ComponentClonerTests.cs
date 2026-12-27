// File: ComponentClonerTests.cs
// Purpose: Unit tests for fresh component copies used by copy/paste.
// Part of: Elemental Synthesis - Game Specification

using NUnit.Framework;
using ElementalSynthesis.Core;

namespace ElementalSynthesis.Core.Tests;

[TestFixture]
public class ComponentClonerTests
{
    [Test]
    public void CreateFreshCopy_Container_DoesNotCopyStoredContents()
    {
        var source = new MatterContainer((0, 0));
        source.TryAdd(new Compound(new Atom(1, 0, 0, 0, 3)));

        var copy = ComponentCloner.CreateFreshCopy(source, (4, 4));

        var container = copy as MatterContainer;
        Assert.That(container, Is.Not.Null);
        Assert.That(container!.Items, Is.Empty);
        Assert.That(container.Count, Is.EqualTo(0));
        Assert.That(container.Position, Is.EqualTo((4, 4)));
    }

    [Test]
    public void CreateFreshCopy_Container_CopiesAlarmConfigurationAsFreshUntriggeredAlarm()
    {
        var source = new MatterContainer((0, 0));
        var alarm = new ContainerAlarm(ContainerAlarmCondition.CountGreaterThan, 0);
        source.AddAlarm(alarm);
        source.TryAdd(new Compound(new Atom(1, 0, 0, 0, 3)));

        var copy = (MatterContainer)ComponentCloner.CreateFreshCopy(source, (4, 4));

        var copiedAlarm = copy.Alarms.Single();
        Assert.Multiple(() =>
        {
            Assert.That(copy.Count, Is.Zero);
            Assert.That(copiedAlarm.Id, Is.Not.EqualTo(alarm.Id));
            Assert.That(copiedAlarm.Condition, Is.EqualTo(ContainerAlarmCondition.CountGreaterThan));
            Assert.That(copiedAlarm.Threshold, Is.Zero);
            Assert.That(copiedAlarm.IsTriggered, Is.False);
        });
    }

    [Test]
    public void CreateFreshCopy_CoreStabilizer_CopiesElementAndOutputSide()
    {
        var source = new CoreStabilizer((0, 0));
        source.ElementType = 7;
        source.SetOutputSide(PortSide.Right);

        var copy = ComponentCloner.CreateFreshCopy(source, (1, 1));

        var stabilizer = copy as CoreStabilizer;
        Assert.That(stabilizer, Is.Not.Null);
        Assert.That(stabilizer!.ElementType, Is.EqualTo(7));
        Assert.That(stabilizer.OutputSide, Is.EqualTo(PortSide.Right));
        Assert.That(stabilizer.Outputs, Is.EqualTo((0, 1, 0, 0)));
    }

    [Test]
    public void CreateFreshCopy_ElectronFilter_CopiesConditionsButNotBuffers()
    {
        var source = new ElectronFilterComponent((0, 0))
        {
            TopMode = "exact",
            TopValue = 2,
            RightMode = "less",
            RightValue = 3,
            BottomMode = "more",
            BottomValue = 1,
            LeftMode = "any"
        };
        source.EnqueueInput(new Compound(new Atom(1, 1, 1, 1, 5)));

        var copy = ComponentCloner.CreateFreshCopy(source, (0, 0));

        var filter = copy as ElectronFilterComponent;
        Assert.That(filter, Is.Not.Null);
        Assert.That(filter!.TopMode, Is.EqualTo("exact"));
        Assert.That(filter.TopValue, Is.EqualTo(2));
        Assert.That(filter.RightMode, Is.EqualTo("less"));
        Assert.That(filter.BottomMode, Is.EqualTo("more"));
        Assert.That(filter.PendingCount, Is.EqualTo(0));
        Assert.That(filter.SuccessCount, Is.EqualTo(0));
    }

    [Test]
    public void CreateFreshCopy_CompoundFilter_CopiesConditionButNotBuffers()
    {
        var source = new CompoundNumberFilter((0, 0))
        {
            Mode = "more",
            Value = 12,
            TimeReductionLevel = 7
        };
        source.EnqueueInput(new Compound(new Atom(0, 0, 0, 0, 12)));

        var copy = ComponentCloner.CreateFreshCopy(source, (3, 3));

        var filter = copy as CompoundNumberFilter;
        Assert.That(filter, Is.Not.Null);
        Assert.That(filter!.Mode, Is.EqualTo("more"));
        Assert.That(filter.Value, Is.EqualTo(12));
        Assert.That(filter.TimeReductionLevel, Is.EqualTo(7));
        Assert.That(filter.PendingCount, Is.EqualTo(0));
    }

    [Test]
    public void CreateFreshCopy_CompoundShapeFilter_CopiesModeAndSkeleton()
    {
        var source = new CompoundShapeFilter((0, 0)) { MatchMode = CompoundShapeFilter.ContainsMode };
        source.SetLinks(new[] { new ShapeLink((0, 0), (1, 0), 2) });

        var copy = ComponentCloner.CreateFreshCopy(source, (0, 0));

        var filter = copy as CompoundShapeFilter;
        Assert.That(filter, Is.Not.Null);
        Assert.That(filter!.MatchMode, Is.EqualTo(CompoundShapeFilter.ContainsMode));
        Assert.That(filter.Links, Has.Count.EqualTo(1));
        Assert.That(filter.Links[0].From, Is.EqualTo((0, 0)));
        Assert.That(filter.Links[0].To, Is.EqualTo((1, 0)));
        Assert.That(filter.Links[0].Strength, Is.EqualTo(2));
    }

    [Test]
    public void CreateFreshCopy_Rotator_CopiesDirectionButNotQueues()
    {
        var source = new RotatorComponent((0, 0)) { Direction = "counterclockwise" };
        source.EnqueueInput(new Atom(1, 0, 0, 0, 1));

        var copy = ComponentCloner.CreateFreshCopy(source, (2, 2));

        var rotator = copy as RotatorComponent;
        Assert.That(rotator, Is.Not.Null);
        Assert.That(rotator!.Direction, Is.EqualTo("counterclockwise"));
        Assert.That(rotator.OutputCount, Is.EqualTo(0));
        Assert.That(rotator.InputCount, Is.EqualTo(0));
    }

    [Test]
    public void CreateFreshCopy_ElectronEmitter_CopiesUpgradeLevel()
    {
        var source = new ElectronEmitter((0, 0));
        source.Upgrade();
        source.Upgrade();

        var copy = ComponentCloner.CreateFreshCopy(source, (0, 0));

        var emitter = copy as ElectronEmitter;
        Assert.That(emitter, Is.Not.Null);
        Assert.That(emitter!.UpgradeLevel, Is.EqualTo(3));
        Assert.That(emitter.MaximumAtomCharge, Is.EqualTo(3));
    }

    [Test]
    public void CreateFreshCopy_LockedProcessingComponent_IsUnlockedAndIdle()
    {
        var source = new RotatorComponent((0, 0))
        {
            IsLocked = true,
            State = ComponentState.Processing
        };

        var copy = ComponentCloner.CreateFreshCopy(source, (0, 0));

        Assert.That(copy.IsLocked, Is.False);
        Assert.That(copy.State, Is.EqualTo(ComponentState.Idle));
    }

    [Test]
    public void CreateFreshCopy_RotatedComponent_PreservesRotationAndPorts()
    {
        var source = new RotatorComponent((0, 0));
        source.RotateClockwise();

        var copy = ComponentCloner.CreateFreshCopy(source, (0, 0));

        Assert.That(copy.Rotation, Is.EqualTo(90));
        Assert.That(copy.Inputs, Is.EqualTo(source.Inputs));
        Assert.That(copy.Outputs, Is.EqualTo(source.Outputs));
    }
}
