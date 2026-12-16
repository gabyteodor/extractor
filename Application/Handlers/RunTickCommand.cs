// File: RunTickCommand.cs
// Purpose: MediatR request to advance the game tick loop.
// Part of: Elemental Synthesis - Game Specification

using System;
using System.Collections.Generic;
using MediatR;
using ElementalSynthesis.Core;

namespace ElementalSynthesis.Application.Handlers;

/// <summary>
/// Command to advance the game by one tick.
/// </summary>
public record RunTickCommand(double ElapsedSeconds) : IRequest<RunTickResponse>;

/// <summary>
/// Response for running a game tick.
/// </summary>
public record RunTickResponse(bool Success, int ComponentsProcessed, double ElapsedSeconds);

/// <summary>
/// Handler for RunTickComponent. Grid components have been removed; the tick
/// currently processes no components until the grid is rebuilt.
/// </summary>
public class RunTickHandler : IRequestHandler<RunTickCommand, RunTickResponse>
{
    private readonly IMediator _mediator;

    public RunTickHandler(IMediator mediator)
    {
        _mediator = mediator;
    }

    public async Task<RunTickResponse> Handle(RunTickCommand request, CancellationToken cancellationToken)
    {
        var tick = new GameTick(Array.Empty<Component>(), _mediator);
        bool processed = tick.Tick(request.ElapsedSeconds);

        return new RunTickResponse(processed, 0, request.ElapsedSeconds);
    }
}
