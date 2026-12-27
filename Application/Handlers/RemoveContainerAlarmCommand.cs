// File: RemoveContainerAlarmCommand.cs
// Purpose: MediatR request to remove a placed-container alarm.
// Spec: Section 8.5 - Container Alarms
// Part of: Elemental Synthesis - Game Specification

using ElementalSynthesis.Application.Services;
using MediatR;

namespace ElementalSynthesis.Application.Handlers;

/// <summary>Command to remove a container alarm and its notification.</summary>
public record RemoveContainerAlarmCommand(int X, int Y, Guid AlarmId)
    : IRequest<RemoveContainerAlarmResponse>;

/// <summary>Result of removing a container alarm.</summary>
public record RemoveContainerAlarmResponse(bool Success, string? Error = null);

/// <summary>Handles RemoveContainerAlarmCommand.</summary>
public class RemoveContainerAlarmHandler(GameStateService gameState)
    : IRequestHandler<RemoveContainerAlarmCommand, RemoveContainerAlarmResponse>
{
    public Task<RemoveContainerAlarmResponse> Handle(
        RemoveContainerAlarmCommand request,
        CancellationToken cancellationToken)
    {
        var success = gameState.TryRemoveContainerAlarm(
            (request.X, request.Y), request.AlarmId, out var error);
        return Task.FromResult(new RemoveContainerAlarmResponse(success, error));
    }
}
