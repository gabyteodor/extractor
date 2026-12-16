// File: MediatrRegistration.cs
// Purpose: Extension methods for registering MediatR with pipeline behaviors.
// Spec: Section 20.6 - MediatR Usage
// Part of: Elemental Synthesis - Game Specification

using MediatR;
using Microsoft.Extensions.DependencyInjection;

namespace ElementalSynthesis.Infrastructure;

public static class MediatrRegistration
{
    /// <summary>
    /// Adds MediatR services with pipeline behaviors to the IServiceCollection.
    /// Pipeline order: Logging (outermost) → Performance → Error → Handler (innermost)
    /// </summary>
    /// <param name="services">The IServiceCollection to add services to.</param>
    /// <returns>The modified IServiceCollection.</returns>
    public static IServiceCollection AddMediatRWithBehaviors(this IServiceCollection services)
    {
        // Register MediatR
        services.AddMediatR(cfg =>
        {
            // Register the pipeline behaviors in the correct order:
            // Logging (outermost) → Performance → Error → Handler (innermost)
            cfg.AddBehavior(typeof(IPipelineBehavior<,>), typeof(LoggingPipelineBehavior<,>));
            cfg.AddBehavior(typeof(IPipelineBehavior<,>), typeof(PerformancePipelineBehavior<,>));
            cfg.AddBehavior(typeof(IPipelineBehavior<,>), typeof(ErrorPipelineBehavior<,>));
        });

        // Scan and register all behaviors from the Infrastructure assembly
        // (Additional behaviors can be scanned here)

        return services;
    }
}