// File: ContainerAlarm.cs
// Purpose: Configurable, latched alarm add-on owned by a matter container.
// Spec: Section 8.5 - Container Alarms
// Part of: Elemental Synthesis - Game Specification

using System;

namespace ElementalSynthesis.Core;

/// <summary>
/// One alarm configuration and its latched notification state.
/// </summary>
public sealed class ContainerAlarm
{
    /// <summary>
    /// Creates an alarm. It starts inactive and is not evaluated until a later
    /// successful content change on its container.
    /// </summary>
    /// <param name="condition">The condition to evaluate.</param>
    /// <param name="threshold">The non-negative threshold used by Count &gt; x.</param>
    /// <param name="id">An optional restored identity; a new identity is generated otherwise.</param>
    public ContainerAlarm(ContainerAlarmCondition condition, int threshold = 0, Guid? id = null)
    {
        if (!Enum.IsDefined(typeof(ContainerAlarmCondition), condition))
            throw new ArgumentOutOfRangeException(nameof(condition));
        if (threshold < 0)
            throw new ArgumentOutOfRangeException(nameof(threshold), "Alarm threshold must be 0 or greater.");
        if (id == Guid.Empty)
            throw new ArgumentException("Alarm identity cannot be empty.", nameof(id));

        Id = id ?? Guid.NewGuid();
        Condition = condition;
        Threshold = condition == ContainerAlarmCondition.CountGreaterThan ? threshold : 0;
    }

    /// <summary>The stable identity used to acknowledge or remove this alarm.</summary>
    public Guid Id { get; }

    /// <summary>The condition evaluated after content changes.</summary>
    public ContainerAlarmCondition Condition { get; }

    /// <summary>The threshold for Count &gt; x, or 0 for other conditions.</summary>
    public int Threshold { get; }

    /// <summary>Whether this alarm has a latched notification awaiting acknowledgement.</summary>
    public bool IsTriggered { get; private set; }

    /// <summary>A human-readable description of the configured condition.</summary>
    /// <returns>The condition label shown in the alarms panel.</returns>
    public string DescribeCondition() => Condition switch
    {
        ContainerAlarmCondition.CountChanged => "Count changed",
        ContainerAlarmCondition.CountGreaterThan => $"Count > {Threshold}",
        ContainerAlarmCondition.IsFull => "Is full",
        ContainerAlarmCondition.IsNotEmpty => "Is not empty",
        _ => "Unknown condition"
    };

    internal void Trigger() => IsTriggered = true;

    internal void Acknowledge() => IsTriggered = false;

    internal void RestoreTriggered(bool isTriggered) => IsTriggered = isTriggered;

    internal ContainerAlarm CreateFreshCopy() => new(Condition, Threshold);

    internal bool Matches(int count, int capacity) => Condition switch
    {
        ContainerAlarmCondition.CountChanged => true,
        ContainerAlarmCondition.CountGreaterThan => count > Threshold,
        ContainerAlarmCondition.IsFull => count >= capacity,
        ContainerAlarmCondition.IsNotEmpty => count > 0,
        _ => false
    };
}
