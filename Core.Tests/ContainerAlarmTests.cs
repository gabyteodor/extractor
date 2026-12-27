// File: ContainerAlarmTests.cs
// Purpose: Unit tests for container alarm conditions, latching and suspension.
// Spec: Section 8.5 - Container Alarms
// Part of: Elemental Synthesis - Game Specification

using ElementalSynthesis.Core;
using NUnit.Framework;

namespace ElementalSynthesis.Core.Tests;

[TestFixture]
public class ContainerAlarmTests
{
    [Test]
    public void AddAlarm_CurrentConditionAlreadyMet_DoesNotTriggerImmediately()
    {
        var container = new MatterContainer((0, 0), capacity: 1);
        container.TryAdd(Matter());
        var alarms = new[]
        {
            new ContainerAlarm(ContainerAlarmCondition.CountChanged),
            new ContainerAlarm(ContainerAlarmCondition.CountGreaterThan, 0),
            new ContainerAlarm(ContainerAlarmCondition.IsFull),
            new ContainerAlarm(ContainerAlarmCondition.IsNotEmpty)
        };
        foreach (var alarm in alarms) container.AddAlarm(alarm);

        Assert.That(container.Alarms.Select(alarm => alarm.IsTriggered), Is.All.False);
    }

    [Test]
    public void TryAdd_MultipleConditions_TriggersIndependently()
    {
        var container = new MatterContainer((0, 0), capacity: 2);
        var changed = Add(container, ContainerAlarmCondition.CountChanged);
        var greater = Add(container, ContainerAlarmCondition.CountGreaterThan, 0);
        var full = Add(container, ContainerAlarmCondition.IsFull);
        var notEmpty = Add(container, ContainerAlarmCondition.IsNotEmpty);

        container.TryAdd(Matter());

        Assert.Multiple(() =>
        {
            Assert.That(changed.IsTriggered, Is.True);
            Assert.That(greater.IsTriggered, Is.True);
            Assert.That(notEmpty.IsTriggered, Is.True);
            Assert.That(full.IsTriggered, Is.False);
        });

        container.TryAdd(Matter());
        Assert.That(full.IsTriggered, Is.True);
    }

    [Test]
    public void CountGreaterThan_Threshold_UsesStrictComparison()
    {
        var container = new MatterContainer((0, 0), capacity: 2);
        var alarm = Add(container, ContainerAlarmCondition.CountGreaterThan, 1);

        container.TryAdd(Matter());
        Assert.That(alarm.IsTriggered, Is.False);
        container.TryAdd(Matter());
        Assert.That(alarm.IsTriggered, Is.True);
    }

    [Test]
    public void TryTake_TriggeredAlarm_RemainsLatchedUntilAcknowledged()
    {
        var container = new MatterContainer((0, 0));
        var alarm = Add(container, ContainerAlarmCondition.IsNotEmpty);
        container.TryAdd(Matter());
        Assert.That(alarm.IsTriggered, Is.True);

        container.TryTake(out _);
        Assert.That(alarm.IsTriggered, Is.True);
        Assert.That(container.AcknowledgeAlarm(alarm.Id), Is.True);
        Assert.That(alarm.IsTriggered, Is.False);
        Assert.That(container.AcknowledgeAlarm(alarm.Id), Is.False);
    }

    [Test]
    public void ContentChange_AfterAcknowledgement_CanRetriggerAlarm()
    {
        var container = new MatterContainer((0, 0), capacity: 2);
        var alarm = Add(container, ContainerAlarmCondition.IsNotEmpty);
        container.TryAdd(Matter());
        container.AcknowledgeAlarm(alarm.Id);

        Assert.That(alarm.IsTriggered, Is.False);
        container.TryAdd(Matter());
        Assert.That(alarm.IsTriggered, Is.True);
    }

    [Test]
    public void RejectedMutationsAndCapacityChange_DoNotEvaluateAlarms()
    {
        var container = new MatterContainer((0, 0), capacity: 1);
        container.TryAdd(Matter());
        var changed = Add(container, ContainerAlarmCondition.CountChanged);
        var full = Add(container, ContainerAlarmCondition.IsFull);

        Assert.That(container.TryAdd(Matter()), Is.False);
        container.SetCapacity(2);

        Assert.Multiple(() =>
        {
            Assert.That(changed.IsTriggered, Is.False);
            Assert.That(full.IsTriggered, Is.False);
        });
    }

    [Test]
    public void EmptyPurgeAndWithdrawal_DoNotTriggerCountChanged()
    {
        var container = new MatterContainer((0, 0));
        var alarm = Add(container, ContainerAlarmCondition.CountChanged);

        Assert.That(container.Clear(), Is.Zero);
        Assert.That(container.TryTake(out _), Is.False);
        Assert.That(alarm.IsTriggered, Is.False);
    }

    [Test]
    public void Clear_NonEmpty_ReevaluatesEachInactiveAlarm()
    {
        var container = new MatterContainer((0, 0));
        var changed = Add(container, ContainerAlarmCondition.CountChanged);
        var notEmpty = Add(container, ContainerAlarmCondition.IsNotEmpty);
        container.TryAdd(Matter());
        container.AcknowledgeAlarm(changed.Id);
        container.AcknowledgeAlarm(notEmpty.Id);

        Assert.That(container.Clear(), Is.EqualTo(1));
        Assert.Multiple(() =>
        {
            Assert.That(changed.IsTriggered, Is.True);
            Assert.That(notEmpty.IsTriggered, Is.False);
        });
    }

    [Test]
    public void TryRemoveAlarm_MultipleAlarms_RemovesOnlyRequestedAlarm()
    {
        var container = new MatterContainer((0, 0));
        var first = Add(container, ContainerAlarmCondition.CountChanged);
        var second = Add(container, ContainerAlarmCondition.IsFull);

        Assert.That(container.TryRemoveAlarm(first.Id), Is.True);
        Assert.That(container.Alarms.Select(alarm => alarm.Id), Is.EqualTo(new[] { second.Id }));
    }

    [Test]
    public void SetAlarmsEnabled_InventorySuspension_WaitsForLaterGridChange()
    {
        var container = new MatterContainer((0, 0));
        var alarm = Add(container, ContainerAlarmCondition.IsNotEmpty);
        container.SetAlarmsEnabled(false);

        container.TryAdd(Matter());
        Assert.That(alarm.IsTriggered, Is.False);
        container.SetAlarmsEnabled(true);
        Assert.That(alarm.IsTriggered, Is.False);
        container.TryAdd(Matter());
        Assert.That(alarm.IsTriggered, Is.True);
    }

    [Test]
    public void AddAlarm_DuplicateIdentity_Throws()
    {
        var container = new MatterContainer((0, 0));
        var alarm = Add(container, ContainerAlarmCondition.CountChanged);

        Assert.Throws<InvalidOperationException>(() => container.AddAlarm(
            new ContainerAlarm(ContainerAlarmCondition.IsFull, id: alarm.Id)));
    }

    [Test]
    public void ContainerAlarm_NegativeThreshold_Throws() =>
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            new ContainerAlarm(ContainerAlarmCondition.CountGreaterThan, -1));

    private static ContainerAlarm Add(
        MatterContainer container,
        ContainerAlarmCondition condition,
        int threshold = 0)
    {
        var alarm = new ContainerAlarm(condition, threshold);
        container.AddAlarm(alarm);
        return alarm;
    }

    private static Compound Matter() => new(new Atom(1, 0, 0, 0, 7));
}
