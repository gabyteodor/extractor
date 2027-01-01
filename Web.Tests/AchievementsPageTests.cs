// File: AchievementsPageTests.cs
// Purpose: Verifies the Achievements page rendering and reward claim interaction.
// Spec: Section 27 - Achievements
// Part of: Elemental Synthesis - Game Specification

using System.Reflection;
using System.Threading.Tasks;
using ElementalSynthesis.Application.Services;
using ElementalSynthesis.Core;
using ElementalSynthesis.Web.Services;
using MediatR;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.JSInterop;
using NUnit.Framework;
using AchievementsPage = ElementalSynthesis.Web.Pages.Achievements;

namespace ElementalSynthesis.Web.Tests;

[TestFixture]
public class AchievementsPageTests
{
    [Test]
    public async Task AchievementsPage_FreshState_ShowsAllLockedAndCounts()
    {
        var state = new GameStateService();

        var html = await RenderPage(state);

        Assert.Multiple(() =>
        {
            Assert.That(html, Does.Contain(">Achievements</h1>"));
            Assert.That(html, Does.Contain($"0 / {AchievementCatalog.All.Count}"));
            Assert.That(html, Does.Contain("Packed Container"));
            Assert.That(html, Does.Contain("First Compound"));
            Assert.That(html, Does.Contain("Full Circle"));
            Assert.That(html, Does.Contain("10,000 money"));
            Assert.That(html, Does.Contain("1x EE"));
            Assert.That(html, Does.Contain("1x CS"));
            Assert.That(html, Does.Contain("25,000 money"));
            Assert.That(html, Does.Contain("1x CCF"));
            Assert.That(html, Does.Contain("Locked"));
            Assert.That(html, Does.Not.Contain("Claim reward"));
        });
    }

    [Test]
    public async Task AchievementsPage_UnlockedAchievement_ShowsCompletedAndClaimButton()
    {
        var state = new GameStateService();
        state.Achievements.Unlock(AchievementIds.FillContainer);

        var html = await RenderPage(state);

        Assert.Multiple(() =>
        {
            Assert.That(html, Does.Contain($"1 / {AchievementCatalog.All.Count}"));
            Assert.That(html, Does.Contain("Completed"));
            Assert.That(html, Does.Contain("Claim reward"));
        });
    }

    [Test]
    public async Task AchievementsPage_ClaimedAchievement_ShowsClaimed()
    {
        var state = new GameStateService();
        state.Achievements.Unlock(AchievementIds.CreateCompound);
        Assert.That(state.TryClaimAchievement(
            AchievementIds.CreateCompound, out _, out _, out _, out _), Is.True);

        var html = await RenderPage(state);

        Assert.Multiple(() =>
        {
            Assert.That(html, Does.Contain("Claimed"));
            Assert.That(html, Does.Not.Contain("Claim reward"));
        });
    }

    [Test]
    public async Task AchievementsPage_ClaimMethod_ClaimsRewardAndUpdatesState()
    {
        var state = new GameStateService();
        state.Achievements.Unlock(AchievementIds.FillContainer);
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddSingleton(state);
        services.AddMediatR(configuration =>
            configuration.RegisterServicesFromAssembly(typeof(GameStateService).Assembly));
        await using var provider = services.BuildServiceProvider();

        var page = new AchievementsPage();
        typeof(AchievementsPage).GetProperty("GameState", BindingFlags.NonPublic | BindingFlags.Instance)!
            .SetValue(page, state);
        typeof(AchievementsPage).GetProperty("Mediator", BindingFlags.NonPublic | BindingFlags.Instance)!
            .SetValue(page, provider.GetRequiredService<IMediator>());
        var claim = typeof(AchievementsPage).GetMethod("Claim", BindingFlags.NonPublic | BindingFlags.Instance)!;

        await (Task)claim.Invoke(page, new object[] { AchievementCatalog.Find(AchievementIds.FillContainer)! })!;

        var resultMessage = typeof(AchievementsPage)
            .GetField("resultMessage", BindingFlags.NonPublic | BindingFlags.Instance)!
            .GetValue(page) as string;
        var resultSucceeded = typeof(AchievementsPage)
            .GetField("resultSucceeded", BindingFlags.NonPublic | BindingFlags.Instance)!
            .GetValue(page);

        Assert.Multiple(() =>
        {
            Assert.That(state.IsAchievementClaimed(AchievementIds.FillContainer), Is.True);
            Assert.That(state.Money, Is.EqualTo(10_000));
            Assert.That(state.Inventory.CurrentSlots, Is.EqualTo(2));
            Assert.That(resultSucceeded, Is.EqualTo(true));
            Assert.That(resultMessage, Does.Contain("Claimed Packed Container"));
            Assert.That(resultMessage, Does.Contain("10000 money"));
        });
    }

    private static async Task<string> RenderPage(GameStateService state)
    {
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddSingleton(state);
        services.AddSingleton<IJSRuntime>(new NoopJsRuntime());
        services.AddSingleton(new GameSettings());
        services.AddSingleton<NavigationManager>(new TestNavigationManager());
        services.AddMediatR(configuration =>
            configuration.RegisterServicesFromAssembly(typeof(GameStateService).Assembly));
        await using var provider = services.BuildServiceProvider();
        await using var renderer = new HtmlRenderer(provider, provider.GetRequiredService<ILoggerFactory>());

        return await renderer.Dispatcher.InvokeAsync(async () =>
        {
            var output = await renderer.RenderComponentAsync<AchievementsPage>(ParameterView.Empty);
            return output.ToHtmlString();
        });
    }

    private sealed class TestNavigationManager : NavigationManager
    {
        public TestNavigationManager() => Initialize("http://localhost/", "http://localhost/");

        protected override void NavigateToCore(string uri, bool forceLoad)
        {
        }
    }
}
