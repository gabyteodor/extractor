// File: ContainerAlarmHandlerTests.cs
// Purpose: Tests alarm commands, production triggering and inventory suspension.
// Spec: Section 8.5 - Container Alarms
// Part of: Elemental Synthesis - Game Specification

using ElementalSynthesis.Application.Handlers;
using ElementalSynthesis.Application.Services;
using ElementalSynthesis.Core;
using NUnit.Framework;

namespace ElementalSynthesis.Application.Tests;

[TestFixture]
public class ContainerAlarmHandlerTests
{
    [Test]
    public async Task AddContainerAlarmHandler_PlacedContainer_AddsInactiveAlarm()
    {
        var state = new GameStateService();
        var container = new MatterContainer((2, 3));
        container.TryAdd(Matter());
        state.Grid.TryPlace(container);
        var handler = new AddContainerAlarmHandler(state);

        var response = await handler.Handle(new AddContainerAlarmCommand(
            2, 3, ContainerAlarmCondition.IsNotEmpty), CancellationToken.None);

        Assert.Multiple(() =>
        {
            Assert.That(response.Success, Is.True);
            Assert.That(response.AlarmId, Is.Not.EqualTo(Guid.Empty));
            Assert.That(container.Alarms.Single().IsTriggered, Is.False);
        });
    }

    [Test]
    public async Task AddContainerAlarmHandler_NegativeThreshold_FailsWithoutAddingAlarm()
    {
        var state = new GameStateService();
        state.Grid.TryPlace(new MatterContainer((0, 0)));
        var handler = new AddContainerAlarmHandler(state);

        var response = await handler.Handle(new AddContainerAlarmCommand(
            0, 0, ContainerAlarmCondition.CountGreaterThan, -1), CancellationToken.None);

        Assert.Multiple(() =>
        {
            Assert.That(response.Success, Is.False);
            Assert.That(response.Error, Does.Contain("0 or greater"));
            Assert.That(state.Grid.Components.OfType<MatterContainer>().Single().Alarms, Is.Empty);
        });
    }

    [Test]
    public async Task RemoveContainerAlarmHandler_MultipleAlarms_RemovesRequestedAlarm()
    {
        var state = new GameStateService();
        var container = new MatterContainer((0, 0));
        state.Grid.TryPlace(container);
        state.TryAddContainerAlarm((0, 0), ContainerAlarmCondition.CountChanged, 0, out var first, out _);
        state.TryAddContainerAlarm((0, 0), ContainerAlarmCondition.IsFull, 0, out var second, out _);
        var handler = new RemoveContainerAlarmHandler(state);

        var response = await handler.Handle(
            new RemoveContainerAlarmCommand(0, 0, first), CancellationToken.None);

        Assert.Multiple(() =>
        {
            Assert.That(response.Success, Is.True);
            Assert.That(container.Alarms.Select(alarm => alarm.Id), Is.EqualTo(new[] { second }));
        });
    }

    [Test]
    public async Task AcknowledgeContainerAlarmHandler_TriggeredAlarm_ClearsLatchedState()
    {
        var state = new GameStateService();
        var container = new MatterContainer((0, 0));
        state.Grid.TryPlace(container);
        state.TryAddContainerAlarm((0, 0), ContainerAlarmCondition.IsNotEmpty, 0, out var id, out _);
        container.TryAdd(Matter());
        var handler = new AcknowledgeContainerAlarmHandler(state);

        var response = await handler.Handle(
            new AcknowledgeContainerAlarmCommand(0, 0, id), CancellationToken.None);

        Assert.Multiple(() =>
        {
            Assert.That(response.Success, Is.True);
            Assert.That(container.Alarms.Single().IsTriggered, Is.False);
        });
    }

    [Test]
    public void Advance_StarterContainerAlarm_TriggersAfterProduction()
    {
        var state = new GameStateService(includeStarterNetwork: true);
        var container = state.Grid.Components.OfType<MatterContainer>().Single();
        state.TryAddContainerAlarm(container.Position, ContainerAlarmCondition.IsNotEmpty, 0, out _, out _);

        state.Advance(2);

        Assert.That(container.Alarms.Single().IsTriggered, Is.True);
    }

    [Test]
    public void StoreAndRestoreContainer_Alarms_SuspendUntilLaterContentChange()
    {
        var state = new GameStateService();
        var container = new MatterContainer((0, 0), capacity: 2);
        state.Grid.TryPlace(container);
        state.TryAddContainerAlarm((0, 0), ContainerAlarmCondition.IsNotEmpty, 0, out var id, out _);
        container.TryAdd(Matter());
        container.TryAdd(Matter());
        container.AcknowledgeAlarm(id);

        Assert.That(state.TryStoreContainer((0, 0), out var slot, out _), Is.True);
        Assert.That(state.TryPurgeInventoryContainer(slot, out _, out _), Is.True);
        Assert.Multiple(() =>
        {
            Assert.That(container.AlarmsEnabled, Is.False);
            Assert.That(container.Alarms.Single().IsTriggered, Is.False);
        });

        Assert.That(state.TryRestoreComponent(slot, out _, out _, out _, out _), Is.True);
        Assert.That(container.AlarmsEnabled, Is.True);
        Assert.That(container.Alarms.Single().IsTriggered, Is.False);
        container.TryAdd(Matter());
        Assert.That(container.Alarms.Single().IsTriggered, Is.True);
    }

    [Test]
    public void CaptureSave_RestoreSave_InventoryContainer_PreservesLatchedAlarmAndSuspension()
    {
        var state = new GameStateService();
        var container = new MatterContainer((0, 0), capacity: 1);
        state.Grid.TryPlace(container);
        state.TryAddContainerAlarm((0, 0), ContainerAlarmCondition.IsNotEmpty, 0, out _, out _);
        container.TryAdd(Matter());
        Assert.That(state.TryStoreContainer((0, 0), out _, out _), Is.True);
        var save = GameSaveSerializer.Deserialize(GameSaveSerializer.Serialize(state.CaptureSave()));
        var restored = new GameStateService();

        Assert.That(restored.TryRestoreSave(save), Is.True);
        var restoredContainer = (MatterContainer)restored.Inventory.Slots[0].Component!;
        Assert.Multiple(() =>
        {
            Assert.That(restoredContainer.AlarmsEnabled, Is.False);
            Assert.That(restoredContainer.Alarms.Single().IsTriggered, Is.True);
        });

        Assert.That(restored.TryRestoreComponent(0, out _, out _, out _, out _), Is.True);
        Assert.Multiple(() =>
        {
            Assert.That(restoredContainer.AlarmsEnabled, Is.True);
            Assert.That(restoredContainer.Alarms.Single().IsTriggered, Is.True);
        });
    }

    private static Compound Matter() => new(new Atom(1, 0, 0, 0, 7));
}
