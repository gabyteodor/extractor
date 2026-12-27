// File: GameStateService.Alarms.cs
// Purpose: Synchronized configuration and acknowledgement of placed-container alarms.
// Spec: Section 8.5 - Container Alarms
// Part of: Elemental Synthesis - Game Specification

using ElementalSynthesis.Core;

namespace ElementalSynthesis.Application.Services;

public partial class GameStateService
{
    /// <summary>Adds an inactive alarm to a placed container.</summary>
    /// <param name="position">Grid position of the container.</param>
    /// <param name="condition">The condition to evaluate after content changes.</param>
    /// <param name="threshold">The non-negative threshold for Count &gt; x.</param>
    /// <param name="alarmId">Identity of the added alarm, or empty on failure.</param>
    /// <param name="error">Failure reason, or null on success.</param>
    /// <returns>true when the alarm was attached.</returns>
    public bool TryAddContainerAlarm(
        (int X, int Y) position,
        ContainerAlarmCondition condition,
        int threshold,
        out Guid alarmId,
        out string? error)
    {
        alarmId = Guid.Empty;
        error = null;

        lock (_syncRoot)
        {
            if (Grid.GetAt(position.X, position.Y) is not MatterContainer container)
            {
                error = $"No container at ({position.X}, {position.Y})";
                return false;
            }
            if (!Enum.IsDefined(typeof(ContainerAlarmCondition), condition))
            {
                error = "Unknown alarm condition.";
                return false;
            }
            if (threshold < 0)
            {
                error = "Alarm threshold must be 0 or greater.";
                return false;
            }

            var alarm = new ContainerAlarm(condition, threshold);
            container.AddAlarm(alarm);
            alarmId = alarm.Id;
        }

        Changed?.Invoke(this, EventArgs.Empty);
        return true;
    }

    /// <summary>Removes an alarm and its latched notification from a placed container.</summary>
    /// <param name="position">Grid position of the container.</param>
    /// <param name="alarmId">Identity of the alarm to remove.</param>
    /// <param name="error">Failure reason, or null on success.</param>
    /// <returns>true when the alarm was removed.</returns>
    public bool TryRemoveContainerAlarm(
        (int X, int Y) position,
        Guid alarmId,
        out string? error)
    {
        error = null;
        lock (_syncRoot)
        {
            if (Grid.GetAt(position.X, position.Y) is not MatterContainer container)
            {
                error = $"No container at ({position.X}, {position.Y})";
                return false;
            }
            if (!container.TryRemoveAlarm(alarmId))
            {
                error = $"Alarm {alarmId} was not found on the container.";
                return false;
            }
        }

        Changed?.Invoke(this, EventArgs.Empty);
        return true;
    }

    /// <summary>Acknowledges one latched alarm on a placed container.</summary>
    /// <param name="position">Grid position of the container.</param>
    /// <param name="alarmId">Identity of the triggered alarm to acknowledge.</param>
    /// <param name="error">Failure reason, or null on success.</param>
    /// <returns>true when a triggered alarm was acknowledged.</returns>
    public bool TryAcknowledgeContainerAlarm(
        (int X, int Y) position,
        Guid alarmId,
        out string? error)
    {
        error = null;
        lock (_syncRoot)
        {
            if (Grid.GetAt(position.X, position.Y) is not MatterContainer container)
            {
                error = $"No container at ({position.X}, {position.Y})";
                return false;
            }
            if (!container.AcknowledgeAlarm(alarmId))
            {
                error = $"Triggered alarm {alarmId} was not found on the container.";
                return false;
            }
        }

        Changed?.Invoke(this, EventArgs.Empty);
        return true;
    }
}
