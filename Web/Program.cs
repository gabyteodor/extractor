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

// Register one synchronized game and its continuous production loop.
builder.Services.AddSingleton(new GameStateService(includeStarterNetwork: true) { Money = 10000 });
builder.Services.AddHostedService<ElementalSynthesis.Web.Services.GameLoopService>();

// Shared UI settings (in-memory for now; defaults are all off).
builder.Services.AddSingleton<ElementalSynthesis.Web.Services.GameSettings>();

// Saved blueprints persist on the server file system across restarts.
builder.Services.AddSingleton(new BlueprintLibrary(
    Path.Combine(builder.Environment.ContentRootPath, "blueprints.json")));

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