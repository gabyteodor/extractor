// File: SettingsPageTests.cs
// Purpose: Verifies the settings page and the shared UI settings defaults.
// Part of: Elemental Synthesis - Game Specification

using ElementalSynthesis.Web.Services;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using NUnit.Framework;
using SettingsPage = ElementalSynthesis.Web.Pages.Settings;

namespace ElementalSynthesis.Web.Tests;

[TestFixture]
public class SettingsPageTests
{
    [Test]
    public void GameSettings_Default_ShowZeroElectronsIsFalse()
    {
        Assert.That(new GameSettings().ShowZeroElectrons, Is.False);
    }

    [Test]
    public async Task SettingsPage_RendersZeroElectronToggle()
    {
        var html = await RenderSettings(new GameSettings());

        Assert.That(html, Does.Contain("Show 0 in compound preview"));
        Assert.That(html, Does.Contain("type=\"checkbox\""));
        Assert.That(html, Does.Not.Contain("checked"));
    }

    [Test]
    public async Task SettingsPage_WhenZeroElectronsEnabled_RendersCheckedToggle()
    {
        var html = await RenderSettings(new GameSettings { ShowZeroElectrons = true });

        Assert.That(html, Does.Contain("checked"));
    }

    private static async Task<string> RenderSettings(GameSettings settings)
    {
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddSingleton(settings);
        await using var provider = services.BuildServiceProvider();
        await using var renderer = new HtmlRenderer(provider, provider.GetRequiredService<ILoggerFactory>());

        return await renderer.Dispatcher.InvokeAsync(async () =>
        {
            var output = await renderer.RenderComponentAsync<SettingsPage>(ParameterView.Empty);
            return output.ToHtmlString();
        });
    }
}
