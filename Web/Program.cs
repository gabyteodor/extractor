using ElementalSynthesis.Application.Services;
using ElementalSynthesis.Core;
using ElementalSynthesis.Infrastructure;
using ElementalSynthesis.Web.Identity;
using ElementalSynthesis.Web.Services;
using MediatR;
using Microsoft.AspNetCore.Components.Server.Circuits;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddRazorPages();

// Identity persistence. The connection string stays in configuration, never in code.
var connectionString = builder.Configuration.GetConnectionString("DefaultConnection")
    ?? throw new InvalidOperationException("Connection string 'DefaultConnection' was not found.");
builder.Services.AddDbContext<ApplicationDbContext>(options =>
    options.UseSqlServer(connectionString));

builder.Services.AddIdentity<ApplicationUser, IdentityRole>(options =>
    {
        // Accounts must activate (confirm email) before they can sign in.
        options.SignIn.RequireConfirmedEmail = true;
        options.User.RequireUniqueEmail = true;

        options.Password.RequiredLength = 8;
        options.Password.RequireDigit = true;
        options.Password.RequireLowercase = true;
        options.Password.RequireUppercase = false;
        options.Password.RequireNonAlphanumeric = false;

        options.Lockout.AllowedForNewUsers = true;
        options.Lockout.MaxFailedAccessAttempts = 5;
        options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(5);
    })
    .AddEntityFrameworkStores<ApplicationDbContext>()
    .AddDefaultTokenProviders();

builder.Services.ConfigureApplicationCookie(options =>
{
    options.LoginPath = "/Account/Login";
    options.LogoutPath = "/Account/Logout";
    options.AccessDeniedPath = "/Account/AccessDenied";
    options.Cookie.Name = "ElementalSynthesis.Auth";
    options.ExpireTimeSpan = TimeSpan.FromHours(12);
    options.SlidingExpiration = true;
});

builder.Services.AddAuthorization();
builder.Services.AddHttpContextAccessor();
builder.Services.AddCascadingAuthenticationState();
builder.Services.AddServerSideBlazor();

// One game state per user, restored from disk, advanced by a single shared production loop.
builder.Services.AddSingleton<IGameSaveStore>(sp => new FileGameSaveStore(
    Path.Combine(builder.Environment.ContentRootPath, "saves"),
    sp.GetRequiredService<ILogger<FileGameSaveStore>>()));
builder.Services.AddSingleton<GamePersistenceStatus>();
// The Schematix market is server-wide and persists in one shared file.
builder.Services.AddSingleton(new SchematicMarket(
    Path.Combine(builder.Environment.ContentRootPath, "market.json")));
builder.Services.AddSingleton<GameSessionManager>();
// Temporary win compound until target synthesis configuration exists:
// a vertical chain of atoms 1-2-3-4, each with one electron on every side.
builder.Services.AddSingleton(WinCondition.FromNotation(
    "{ ((0,0) 1 156, (0,1) 2 156, (0,2) 3 156, (0,3) 4 156), ((1,2), (2,3), (3,4)) }"));
builder.Services.AddScoped<PlayerContext>();
builder.Services.AddScoped(sp => sp.GetRequiredService<GameSessionManager>()
    .GetOrCreate(sp.GetRequiredService<PlayerContext>().UserId));
builder.Services.AddHostedService<ElementalSynthesis.Web.Services.GameLoopService>();
builder.Services.AddHostedService<GamePersistenceService>();

// UI settings are per player and persist on the server file system.
var settingsRoot = Path.Combine(builder.Environment.ContentRootPath, "settings");
builder.Services.AddScoped(sp => new ElementalSynthesis.Web.Services.GameSettings(
    Path.Combine(settingsRoot, $"{sp.GetRequiredService<PlayerContext>().UserId}.json")));

// Saved blueprints persist per user on the server file system.
var blueprintRoot = Path.Combine(builder.Environment.ContentRootPath, "blueprints");
builder.Services.AddScoped(sp => new BlueprintLibrary(
    Path.Combine(blueprintRoot, $"{sp.GetRequiredService<PlayerContext>().UserId}.json")));

// Account activation and its (currently logging-only) email transport.
builder.Services.AddScoped<AccountActivationService>();
builder.Services.AddSingleton<ActivationCodeStore>();
builder.Services.AddSingleton<IAccountEmailSender, LoggingAccountEmailSender>();

// Exactly one active game instance per user; a newer circuit supersedes the old one.
builder.Services.AddSingleton<UserSessionRegistry>();
builder.Services.AddScoped<PlayerSession>();
builder.Services.AddScoped<CircuitHandler, PlayerCircuitHandler>();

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

// Create the Identity schema on first run. No migrations are checked in yet.
using (var scope = app.Services.CreateScope())
{
    var database = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
    await database.Database.EnsureCreatedAsync();
}

if (app.Environment.IsDevelopment())
{
    app.UseDeveloperExceptionPage();
}

app.UseHttpsRedirection();

app.UseStaticFiles();
app.UseRouting();

app.UseAuthentication();
app.UseAuthorization();

// The game and its SignalR hub are only reachable by signed-in users.
app.MapBlazorHub().RequireAuthorization();
app.MapRazorPages();
app.MapFallbackToPage("/_Host").RequireAuthorization();

app.Run();
