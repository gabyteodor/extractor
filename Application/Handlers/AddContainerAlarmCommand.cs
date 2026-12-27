// File: AddContainerAlarmCommand.cs
// Purpose: MediatR request to attach an alarm to a placed container.
// Spec: Section 8.5 - Container Alarms
// Part of: Elemental Synthesis - Game Specification

using ElementalSynthesis.Application.Services;
using ElementalSynthesis.Core;
using MediatR;

namespace ElementalSynthesis.Application.Handlers;

/// <summary>Command to add an inactive container alarm.</summary>
public record AddContainerAlarmCommand(
    int X,
    int Y,
    ContainerAlarmCondition Condition,
    int Threshold = 0) : IRequest<AddContainerAlarmResponse>;

/// <summary>Result of adding a container alarm.</summary>
public record AddContainerAlarmResponse(bool Success, Guid AlarmId, string? Error = null);

/// <summary>Handles AddContainerAlarmCommand.</summary>
public class AddContainerAlarmHandler(GameStateService gameState)
    : IRequestHandler<AddContainerAlarmCommand, AddContainerAlarmResponse>
{
    public Task<AddContainerAlarmResponse> Handle(
        AddContainerAlarmCommand request,
        CancellationToken cancellationToken)
    {
        var success = gameState.TryAddContainerAlarm(
            (request.X, request.Y), request.Condition, request.Threshold, out var alarmId, out var error);
        return Task.FromResult(new AddContainerAlarmResponse(success, alarmId, error));
    }
}
