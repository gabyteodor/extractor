// File: AcknowledgeContainerAlarmCommand.cs
// Purpose: MediatR request to acknowledge a triggered placed-container alarm.
// Spec: Section 8.5 - Container Alarms
// Part of: Elemental Synthesis - Game Specification

using ElementalSynthesis.Application.Services;
using MediatR;

namespace ElementalSynthesis.Application.Handlers;

/// <summary>Command to acknowledge one triggered container alarm.</summary>
public record AcknowledgeContainerAlarmCommand(int X, int Y, Guid AlarmId)
    : IRequest<AcknowledgeContainerAlarmResponse>;

/// <summary>Result of acknowledging a container alarm.</summary>
public record AcknowledgeContainerAlarmResponse(bool Success, string? Error = null);

/// <summary>Handles AcknowledgeContainerAlarmCommand.</summary>
public class AcknowledgeContainerAlarmHandler(GameStateService gameState)
    : IRequestHandler<AcknowledgeContainerAlarmCommand, AcknowledgeContainerAlarmResponse>
{
    public Task<AcknowledgeContainerAlarmResponse> Handle(
        AcknowledgeContainerAlarmCommand request,
        CancellationToken cancellationToken)
    {
        var success = gameState.TryAcknowledgeContainerAlarm(
            (request.X, request.Y), request.AlarmId, out var error);
        return Task.FromResult(new AcknowledgeContainerAlarmResponse(success, error));
    }
}
