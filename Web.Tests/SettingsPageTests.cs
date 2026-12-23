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
    public void GameSettings_Default_HideAnimationsAndWarningsAreFalse()
    {
        var settings = new GameSettings();

        Assert.Multiple(() =>
        {
            Assert.That(settings.HideAnimations, Is.False);
            Assert.That(settings.HideWarnings, Is.False);
        });
    }

    [Test]
    public async Task SettingsPage_RendersAnimationAndWarningToggles()
    {
        var html = await RenderSettings(new GameSettings());

        Assert.Multiple(() =>
        {
            Assert.That(html, Does.Contain("Hide animations"));
            Assert.That(html, Does.Contain("Hide warnings"));
        });
    }

    [Test]
    public async Task SettingsPage_WhenHideAnimationsEnabled_RendersCheckedToggle()
    {
        var html = await RenderSettings(new GameSettings { HideAnimations = true });

        Assert.That(html, Does.Contain("checked"));
    }

    [Test]
    public async Task SettingsPage_WhenHideWarningsEnabled_RendersCheckedToggle()
    {
        var html = await RenderSettings(new GameSettings { HideWarnings = true });

        Assert.That(html, Does.Contain("checked"));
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

    [Test]
    public void GameSettings_SaveAndReload_RoundTripsValues()
    {
        var path = Path.Combine(Path.GetTempPath(), "es-settings-" + Guid.NewGuid().ToString("N") + ".json");
        try
        {
            var settings = new GameSettings(path)
            {
                ShowZeroElectrons = true,
                HideAnimations = true,
                HideWarnings = true
            };
            settings.Save();

            var reloaded = new GameSettings(path);

            Assert.Multiple(() =>
            {
                Assert.That(reloaded.ShowZeroElectrons, Is.True);
                Assert.That(reloaded.HideAnimations, Is.True);
                Assert.That(reloaded.HideWarnings, Is.True);
            });
        }
        finally
        {
            if (File.Exists(path)) File.Delete(path);
        }
    }

    [Test]
    public void GameSettings_CorruptFile_KeepsDefaults()
    {
        var path = Path.Combine(Path.GetTempPath(), "es-settings-" + Guid.NewGuid().ToString("N") + ".json");
        File.WriteAllText(path, "not json");
        try
        {
            var settings = new GameSettings(path);

            Assert.Multiple(() =>
            {
                Assert.That(settings.ShowZeroElectrons, Is.False);
                Assert.That(settings.HideAnimations, Is.False);
                Assert.That(settings.HideWarnings, Is.False);
            });
        }
        finally
        {
            File.Delete(path);
        }
    }

    [Test]
    public void GameSettings_WithoutFilePath_SaveKeepsValuesInMemory()
    {
        var settings = new GameSettings { HideAnimations = true };

        Assert.DoesNotThrow(() => settings.Save());
        Assert.That(settings.HideAnimations, Is.True);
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
