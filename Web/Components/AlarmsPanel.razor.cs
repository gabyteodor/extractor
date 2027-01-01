// File: AlarmsPanel.razor.cs
// Purpose: Configures container alarms and acknowledges triggered notifications.
// Spec: Section 8.5 - Container Alarms
// Part of: Elemental Synthesis - Game Specification

using ElementalSynthesis.Application.Handlers;
using ElementalSynthesis.Core;
using Microsoft.AspNetCore.Components;

namespace ElementalSynthesis.Web.Components;

public partial class AlarmsPanel : ComponentBase, IDisposable
{
    /// <summary>The grid position shared with the canvas and Production details view.</summary>
    [Parameter]
    public (int X, int Y)? SelectedPosition { get; set; }

    /// <summary>Raised when a triggered alarm selects its container.</summary>
    [Parameter]
    public EventCallback<(int X, int Y)?> SelectedPositionChanged { get; set; }

    /// <summary>Whether the alarms panel is collapsed.</summary>
    [Parameter]
    public bool Collapsed { get; set; }

    /// <summary>Raised when the collapse toggle is clicked.</summary>
    [Parameter]
    public EventCallback<bool> CollapsedChanged { get; set; }

    private ContainerAlarmCondition newCondition = ContainerAlarmCondition.CountChanged;
    private int newThreshold;
    private string? error;

    private MatterContainer? SelectedContainer => SelectedPosition is { } position
        && GameState.Grid.GetAt(position.X, position.Y) is MatterContainer container
            ? container
            : null;

    private IReadOnlyList<AlarmEntry> TriggeredAlarms => GameState.Grid.Components
        .OfType<MatterContainer>()
        .OrderBy(container => container.Position.Y)
        .ThenBy(container => container.Position.X)
        .SelectMany(container => container.Alarms
            .Where(alarm => alarm.IsTriggered)
            .Select(alarm => new AlarmEntry(container, alarm)))
        .ToArray();

    protected override void OnInitialized() => GameState.Changed += OnGameStateChanged;

    private async Task AddAlarmAsync()
    {
        if (SelectedContainer is not { } container) return;
        var response = await Mediator.Send(new AddContainerAlarmCommand(
            container.Position.X, container.Position.Y, newCondition, newThreshold));
        error = response.Success ? null : response.Error;
    }

    private async Task RemoveAlarmAsync(Guid alarmId)
    {
        if (SelectedContainer is not { } container) return;
        var response = await Mediator.Send(new RemoveContainerAlarmCommand(
            container.Position.X, container.Position.Y, alarmId));
        error = response.Success ? null : response.Error;
    }

    private async Task OpenAlarmAsync(MatterContainer container, Guid alarmId)
    {
        var response = await Mediator.Send(new AcknowledgeContainerAlarmCommand(
            container.Position.X, container.Position.Y, alarmId));
        if (!response.Success)
        {
            error = response.Error;
            return;
        }

        error = null;
        await SelectedPositionChanged.InvokeAsync(container.Position);
    }

    private void OnGameStateChanged(object? sender, EventArgs args) =>
        _ = InvokeAsync(StateHasChanged);

    private Task ToggleCollapsedAsync() => CollapsedChanged.InvokeAsync(!Collapsed);

    private static string ConditionLabel(ContainerAlarmCondition condition) => condition switch
    {
        ContainerAlarmCondition.CountChanged => "Count changed",
        ContainerAlarmCondition.CountGreaterThan => "Count > x",
        ContainerAlarmCondition.IsFull => "Is full",
        ContainerAlarmCondition.IsNotEmpty => "Is not empty",
        _ => "Unknown"
    };

    public void Dispose() => GameState.Changed -= OnGameStateChanged;

    private sealed record AlarmEntry(MatterContainer Container, ContainerAlarm Alarm)
    {
        public string Key => $"{Container.Position.X}:{Container.Position.Y}:{Alarm.Id:N}";
    }
}
