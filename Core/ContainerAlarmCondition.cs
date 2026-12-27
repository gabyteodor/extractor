// File: ContainerAlarmCondition.cs
// Purpose: Conditions supported by container alarm add-ons.
// Spec: Section 8.5 - Container Alarms
// Part of: Elemental Synthesis - Game Specification

namespace ElementalSynthesis.Core;

/// <summary>
/// A container state or content change that can trigger an alarm.
/// </summary>
public enum ContainerAlarmCondition
{
    /// <summary>Any successful change to the stored item count.</summary>
    CountChanged,

    /// <summary>The stored item count is strictly greater than a configured threshold.</summary>
    CountGreaterThan,

    /// <summary>The stored item count has reached the container capacity.</summary>
    IsFull,

    /// <summary>The container stores at least one item.</summary>
    IsNotEmpty
}
