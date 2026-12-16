// File: PerformancePipelineBehavior.cs
// Purpose: MediatR pipeline behavior for performance timing.
// Spec: Section 20.6 - MediatR Usage
// Part of: Elemental Synthesis - Game Specification

using System;
using System.Diagnostics;
using System.Threading;
using System.Threading.Tasks;
using MediatR;

namespace ElementalSynthesis.Infrastructure;

public class PerformancePipelineBehavior<TRequest, TResponse> : IPipelineBehavior<TRequest, TResponse>
    where TRequest : notnull
{
    /// <summary>
    /// Invokes the behavior pipeline, measuring execution time.
    /// </summary>
    /// <param "request">The request.</param>
    /// <param "next">The next behavior in the pipeline.</param>
    /// <param "cancellationToken">The cancellation token.</param>
    /// <returns>A task that represents the asynchronous operation.</returns>
    public async Task<TResponse> Handle(TRequest request, RequestHandlerDelegate<TResponse> next, CancellationToken cancellationToken)
    {
        var stopwatch = Stopwatch.StartNew();
        var response = await next();
        stopwatch.Stop();

        Console.WriteLine($"[MediatR Performance] {typeof(TRequest).Name}: {stopwatch.ElapsedMilliseconds}ms");

        return response;
    }
}