// File: SaveStatusTests.cs
// Purpose: Verifies the sidebar persistence indicator text.
// Part of: Elemental Synthesis - Game Specification

using ElementalSynthesis.Web.Components;
using ElementalSynthesis.Web.Services;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using NUnit.Framework;

namespace ElementalSynthesis.Web.Tests;

[TestFixture]
public class SaveStatusTests
{
    [Test]
    public async Task SaveStatus_WhileSaving_RendersSaving()
    {
        var status = new GamePersistenceStatus();
        status.BeginSave("user-1");

        var html = await Render(status);

        Assert.That(html, Does.Contain("Saving"));
    }

    [Test]
    public async Task SaveStatus_AfterSave_RendersTimestamp()
    {
        var status = new GamePersistenceStatus();
        status.EndSave("user-1", succeeded: true);

        var html = await Render(status);

        Assert.That(html, Does.Contain("Saved "));
    }

    [Test]
    public async Task SaveStatus_WhileLoading_RendersLoading()
    {
        var status = new GamePersistenceStatus();
        status.BeginLoad("user-1");

        var html = await Render(status);

        Assert.That(html, Does.Contain("Loading"));
    }

    [Test]
    public async Task SaveStatus_AfterLoad_RendersLoadedTime()
    {
        var status = new GamePersistenceStatus();
        status.EndLoad("user-1", DateTimeOffset.UtcNow);

        var html = await Render(status);

        Assert.That(html, Does.Contain("Loaded "));
    }

    [Test]
    public async Task SaveStatus_NoActivity_RendersNotSavedYet()
    {
        var html = await Render(new GamePersistenceStatus());

        Assert.That(html, Does.Contain("Not saved yet"));
    }

    private static async Task<string> Render(GamePersistenceStatus status)
    {
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddSingleton(status);
        services.AddSingleton<AuthenticationStateProvider>(
            new FakeAuthenticationStateProvider(FakeAuthenticationStateProvider.CreateUser("user-1")));
        services.AddSingleton<IHttpContextAccessor>(new HttpContextAccessor());
        services.AddSingleton<PlayerContext>();
        await using var provider = services.BuildServiceProvider();
        await using var renderer = new HtmlRenderer(provider, provider.GetRequiredService<ILoggerFactory>());

        return await renderer.Dispatcher.InvokeAsync(async () =>
        {
            var output = await renderer.RenderComponentAsync<SaveStatus>(ParameterView.Empty);
            return output.ToHtmlString();
        });
    }
}
