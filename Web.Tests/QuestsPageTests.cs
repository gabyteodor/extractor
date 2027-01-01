// File: QuestsPageTests.cs
// Purpose: Verifies the Quests page rendering and activate/abandon interactions.
// Part of: Elemental Synthesis - Game Specification

using System;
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
using QuestsPage = ElementalSynthesis.Web.Pages.Quests;

namespace ElementalSynthesis.Web.Tests;

[TestFixture]
public class QuestsPageTests
{
    [Test]
    public async Task QuestsPage_FreshState_ShowsEmptyCountsAndSections()
    {
        var state = new GameStateService();

        var html = await RenderPage(state);

        Assert.Multiple(() =>
        {
            Assert.That(html, Does.Contain(">Quests</h1>"));
            Assert.That(html, Does.Contain("0 / 3"));
            Assert.That(html, Does.Contain("No active quests"));
            Assert.That(html, Does.Contain("No stored quests"));
        });
    }

    [Test]
    public async Task QuestsPage_StoredQuest_ShowsObjectiveRewardAndButtons()
    {
        var state = new GameStateService();
        state.Quests.Add(new Quest(
            Guid.NewGuid(), QuestType.AtomExactNucleus, 37, null, Quest.RewardBaseMoney));

        var html = await RenderPage(state);

        Assert.Multiple(() =>
        {
            Assert.That(html, Does.Contain("Rare quest"));
            Assert.That(html, Does.Contain("Stored"));
            Assert.That(html, Does.Contain("Produce an atom with nucleus number 37."));
            Assert.That(html, Does.Contain("10,000"));
            Assert.That(html, Does.Contain("Activate"));
            Assert.That(html, Does.Contain("Abandon"));
        });
    }

    [Test]
    public async Task QuestsPage_ActiveQuest_ShowsInProgressAndTargetPreview()
    {
        var state = new GameStateService();
        var target = RandomCompoundFactory.Create(3, new Random(5));
        var quest = new Quest(
            Guid.NewGuid(),
            QuestType.CompoundExact,
            3,
            QuestFactory.EncodeTarget(target),
            10_000 + 10 * AtomMoneyCalculator.CalculateMoney(target));
        state.Quests.Add(quest);
        Assert.That(state.TryActivateQuest(quest.Id, out _), Is.True);

        var html = await RenderPage(state);

        Assert.Multiple(() =>
        {
            Assert.That(html, Does.Contain("Epic quest"));
            Assert.That(html, Does.Contain("In progress"));
            Assert.That(html, Does.Contain("Produce this exact 3-atom compound."));
            Assert.That(html, Does.Contain("compound-view"));
            Assert.That(html, Does.Contain("Abandon"));
            Assert.That(html, Does.Not.Contain(">Activate<"));
        });
    }

    [Test]
    public async Task QuestsPage_ActivateMethod_ActivatesQuestAndUpdatesResult()
    {
        var state = new GameStateService();
        var quest = new Quest(
            Guid.NewGuid(), QuestType.AtomExactNucleus, 12, null, Quest.RewardBaseMoney);
        state.Quests.Add(quest);
        await using var provider = BuildProvider(state);

        var page = new QuestsPage();
        SetProperty(page, "GameState", state);
        SetProperty(page, "Mediator", provider.GetRequiredService<IMediator>());
        var activate = typeof(QuestsPage).GetMethod("Activate", BindingFlags.NonPublic | BindingFlags.Instance)!;

        await (Task)activate.Invoke(page, new object[] { quest })!;

        var resultMessage = GetField(page, "resultMessage") as string;
        var resultSucceeded = GetField(page, "resultSucceeded");
        Assert.Multiple(() =>
        {
            Assert.That(state.ActiveQuestCount, Is.EqualTo(1));
            Assert.That(state.Quests.Find(quest.Id)!.IsActive, Is.True);
            Assert.That(resultSucceeded, Is.EqualTo(true));
            Assert.That(resultMessage, Does.Contain("Activated quest"));
        });
    }

    [Test]
    public async Task QuestsPage_AbandonMethod_RemovesQuest()
    {
        var state = new GameStateService();
        var quest = new Quest(
            Guid.NewGuid(), QuestType.AtomExactNucleus, 55, null, Quest.RewardBaseMoney);
        state.Quests.Add(quest);
        await using var provider = BuildProvider(state);

        var page = new QuestsPage();
        SetProperty(page, "GameState", state);
        SetProperty(page, "Mediator", provider.GetRequiredService<IMediator>());
        var abandon = typeof(QuestsPage).GetMethod("Abandon", BindingFlags.NonPublic | BindingFlags.Instance)!;

        await (Task)abandon.Invoke(page, new object[] { quest })!;

        var resultMessage = GetField(page, "resultMessage") as string;
        Assert.Multiple(() =>
        {
            Assert.That(state.Quests.Quests, Is.Empty);
            Assert.That(resultMessage, Does.Contain("Abandoned quest"));
        });
    }

    private static async Task<string> RenderPage(GameStateService state)
    {
        await using var provider = BuildProvider(state);
        await using var renderer = new HtmlRenderer(provider, provider.GetRequiredService<ILoggerFactory>());

        return await renderer.Dispatcher.InvokeAsync(async () =>
        {
            var output = await renderer.RenderComponentAsync<QuestsPage>(ParameterView.Empty);
            return output.ToHtmlString();
        });
    }

    private static ServiceProvider BuildProvider(GameStateService state)
    {
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddSingleton(state);
        services.AddSingleton<IJSRuntime>(new NoopJsRuntime());
        services.AddSingleton(new GameSettings());
        services.AddSingleton<NavigationManager>(new TestNavigationManager());
        services.AddMediatR(configuration =>
            configuration.RegisterServicesFromAssembly(typeof(GameStateService).Assembly));
        return services.BuildServiceProvider();
    }

    private static void SetProperty(object target, string name, object value) =>
        target.GetType().GetProperty(name, BindingFlags.NonPublic | BindingFlags.Instance)!
            .SetValue(target, value);

    private static object? GetField(object target, string name) =>
        target.GetType().GetField(name, BindingFlags.NonPublic | BindingFlags.Instance)!.GetValue(target);

    private sealed class TestNavigationManager : NavigationManager
    {
        public TestNavigationManager() => Initialize("http://localhost/", "http://localhost/");

        protected override void NavigateToCore(string uri, bool forceLoad)
        {
        }
    }
}
