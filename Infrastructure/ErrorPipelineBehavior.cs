// File: ErrorPipelineBehavior.cs
// Purpose: MediatR pipeline behavior for error handling.
// Spec: Section 20.6 - MediatR Usage
// Part of: Elemental Synthesis - Game Specification

using System;
using System.Threading;
using System.Threading.Tasks;
using MediatR;

namespace ElementalSynthesis.Infrastructure;

public class ErrorPipelineBehavior<TRequest, TResponse> : IPipelineBehavior<TRequest, TResponse>
    where TRequest : notnull
{
    /// <summary>
    /// Invokes the behavior pipeline, wrapping in error handling.
    /// </summary>
    /// <param "request">The request.</param>
    /// <param "next">The next behavior in the pipeline.</param>
    /// <param "cancellationToken">The cancellation token.</param>
    /// <returns>A task that represents the asynchronous operation.</returns>
    public async Task<TResponse> Handle(TRequest request, RequestHandlerDelegate<TResponse> next, CancellationToken cancellationToken)
    {
        try
        {
            var response = await next();

            // Could add success logging here

            return response;
        }
        catch (Exception ex)
        {
            // Log the error with request context
            Console.WriteLine($"[MediatR Error] Request: {typeof(TRequest).Name}, Error: {ex.Message}");

            // Re-throw or return a default/error response
            throw;
        }
    }
}