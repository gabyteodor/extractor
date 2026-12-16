// File: LoggingPipelineBehavior.cs
// Purpose: MediatR pipeline behavior for logging requests and responses.
// Spec: Section 20.6 - MediatR Usage
// Part of: Elemental Synthesis - Game Specification

using System;
using System.Threading;
using System.Threading.Tasks;
using MediatR;

namespace ElementalSynthesis.Infrastructure;

public class LoggingPipelineBehavior<TRequest, TResponse> : IPipelineBehavior<TRequest, TResponse>
    where TRequest : notnull
{
    /// <summary>
    /// Invokes the behavior pipeline, logging request and response.
    /// </summary>
    /// <param "request">The request.</param>
    /// <param "next">The next behavior in the pipeline.</param>
    /// <param "cancellationToken">The cancellation token.</param>
    /// <returns>A task that represents the asynchronous operation.</returns>
    public async Task<TResponse> Handle(TRequest request, RequestHandlerDelegate<TResponse> next, CancellationToken cancellationToken)
    {
        // Log the request being sent
        Console.WriteLine($"[MediatR] Handling request: {typeof(TRequest).Name}");

        var response = await next();

        // Log the response received
        Console.WriteLine($"[MediatR] Response from: {typeof(TRequest).Name}");

        return response;
    }
}