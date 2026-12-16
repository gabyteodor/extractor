using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.DependencyInjection;
using ElementalSynthesis.Infrastructure;
using ElementalSynthesis.Application.Services;
using MediatR;
using System.Reflection;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddRazorPages();
builder.Services.AddServerSideBlazor();

// Register the game state service as a singleton (shared across Blazor circuits).
builder.Services.AddSingleton<GameStateService>();

// Register MediatR with the Application assembly so handlers are discovered.
builder.Services.AddMediatR(cfg =>
{
    cfg.RegisterServicesFromAssembly(typeof(GameStateService).Assembly);

    // Register pipeline behaviors in the correct order:
    // Logging (outermost) → Performance → Error → Handler (innermost)
    cfg.AddBehavior(typeof(IPipelineBehavior<,>), typeof(LoggingPipelineBehavior<,>));
    cfg.AddBehavior(typeof(IPipelineBehavior<,>), typeof(PerformancePipelineBehavior<,>));
    cfg.AddBehavior(typeof(IPipelineBehavior<,>), typeof(ErrorPipelineBehavior<,>));
});

// Configure the HTTP request pipeline.
var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.UseDeveloperExceptionPage();
}

app.UseHttpsRedirection();

app.UseStaticFiles();
app.UseRouting();

// Map Blazor Hub and fallback to _Host page
app.MapBlazorHub();
app.MapFallbackToPage("/_Host");

app.Run();