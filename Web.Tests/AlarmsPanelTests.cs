// File: AlarmsPanelTests.cs
// Purpose: Verifies alarm panel rendering, configuration and acknowledgement selection.
// Spec: Section 8.5 - Container Alarms
// Part of: Elemental Synthesis - Game Specification

using System.Reflection;
using ElementalSynthesis.Application.Services;
using ElementalSynthesis.Core;
using ElementalSynthesis.Web.Components;
using MediatR;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using NUnit.Framework;

namespace ElementalSynthesis.Web.Tests;

[TestFixture]
public class AlarmsPanelTests
{
    [Test]
    public async Task AlarmsPanel_SelectedContainer_RendersAlarmConfiguration()
    {
        var state = new GameStateService();
        state.Grid.TryPlace(new MatterContainer((2, 3)));

        var html = await RenderPanel(state, (2, 3));

        Assert.Multiple(() =>
        {
            Assert.That(html, Does.Contain("Container (2, 3) alarms"));
            Assert.That(html, Does.Contain("Alarm condition"));
            Assert.That(html, Does.Contain("Count changed"));
            Assert.That(html, Does.Contain("Is full"));
            Assert.That(html, Does.Contain("Is not empty"));
            Assert.That(html, Does.Contain("Add alarm"));
        });
    }

    [Test]
    public async Task AlarmsPanel_TriggeredAlarm_RendersContainerAndCondition()
    {
        var state = new GameStateService();
        var container = new MatterContainer((2, 3));
        container.AddAlarm(new ContainerAlarm(ContainerAlarmCondition.CountGreaterThan, 0));
        container.TryAdd(Matter());
        state.Grid.TryPlace(container);

        var html = await RenderPanel(state);

        Assert.Multiple(() =>
        {
            Assert.That(html, Does.Contain("Container (2, 3)"));
            Assert.That(html, Does.Contain("Count &gt; 0"));
            Assert.That(html, Does.Contain("Acknowledge this alarm and inspect the container"));
        });
    }

    [Test]
    public async Task AlarmsPanel_MultipleTriggeredAlarmsOnOneContainer_RendersSeparateEntries()
    {
        var state = new GameStateService();
        var container = new MatterContainer((2, 3));
        container.AddAlarm(new ContainerAlarm(ContainerAlarmCondition.CountChanged));
        container.AddAlarm(new ContainerAlarm(ContainerAlarmCondition.IsNotEmpty));
        container.TryAdd(Matter());
        state.Grid.TryPlace(container);

        var html = await RenderPanel(state);

        Assert.That(html.Split("class=\"alarm-notification\"").Length - 1, Is.EqualTo(2));
    }

    [Test]
    public async Task AlarmsPanel_AddAlarmAsync_UsesSelectedContainerAndThreshold()
    {
        var state = new GameStateService();
        var container = new MatterContainer((2, 3));
        state.Grid.TryPlace(container);
        await using var provider = CreateProvider(state);
        var panel = CreatePanel(state, provider);
        SetProperty(panel, nameof(AlarmsPanel.SelectedPosition), ((int X, int Y)?)(2, 3));
        SetField(panel, "newCondition", ContainerAlarmCondition.CountGreaterThan);
        SetField(panel, "newThreshold", 4);

        await Invoke(panel, "AddAlarmAsync");

        var alarm = container.Alarms.Single();
        Assert.Multiple(() =>
        {
            Assert.That(alarm.Condition, Is.EqualTo(ContainerAlarmCondition.CountGreaterThan));
            Assert.That(alarm.Threshold, Is.EqualTo(4));
            Assert.That(alarm.IsTriggered, Is.False);
        });
    }

    [Test]
    public async Task AlarmsPanel_OpenAlarmAsync_AcknowledgesAndSelectsContainer()
    {
        var state = new GameStateService();
        var container = new MatterContainer((2, 3));
        var alarm = new ContainerAlarm(ContainerAlarmCondition.IsNotEmpty);
        container.AddAlarm(alarm);
        container.TryAdd(Matter());
        state.Grid.TryPlace(container);
        await using var provider = CreateProvider(state);
        var panel = CreatePanel(state, provider);
        (int X, int Y)? selected = null;
        SetProperty(panel, nameof(AlarmsPanel.SelectedPositionChanged),
            EventCallback.Factory.Create<(int X, int Y)?>(
                new object(), (Action<(int X, int Y)?>)(position => selected = position)));

        await Invoke(panel, "OpenAlarmAsync", container, alarm.Id);

        Assert.Multiple(() =>
        {
            Assert.That(alarm.IsTriggered, Is.False);
            Assert.That(selected, Is.EqualTo((2, 3)));
        });
    }

    private static async Task<string> RenderPanel(
        GameStateService state,
        (int X, int Y)? selectedPosition = null)
    {
        await using var provider = CreateProvider(state);
        await using var renderer = new HtmlRenderer(provider, provider.GetRequiredService<ILoggerFactory>());
        return await renderer.Dispatcher.InvokeAsync(async () =>
        {
            var parameters = selectedPosition is null
                ? ParameterView.Empty
                : ParameterView.FromDictionary(new Dictionary<string, object?>
                {
                    [nameof(AlarmsPanel.SelectedPosition)] = selectedPosition
                });
            var output = await renderer.RenderComponentAsync<AlarmsPanel>(parameters);
            return output.ToHtmlString();
        });
    }

    private static ServiceProvider CreateProvider(GameStateService state)
    {
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddSingleton(state);
        services.AddMediatR(configuration => configuration.RegisterServicesFromAssembly(
            typeof(GameStateService).Assembly));
        return services.BuildServiceProvider();
    }

    private static AlarmsPanel CreatePanel(GameStateService state, IServiceProvider provider)
    {
        var panel = new AlarmsPanel();
        SetProperty(panel, "GameState", state);
        SetProperty(panel, "Mediator", provider.GetRequiredService<IMediator>());
        return panel;
    }

    private static void SetProperty(AlarmsPanel panel, string name, object? value) =>
        typeof(AlarmsPanel).GetProperty(name, BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance)!
            .SetValue(panel, value);

    private static void SetField(AlarmsPanel panel, string name, object? value) =>
        typeof(AlarmsPanel).GetField(name, BindingFlags.NonPublic | BindingFlags.Instance)!
            .SetValue(panel, value);

    private static Task Invoke(AlarmsPanel panel, string name, params object[] args) =>
        (Task)typeof(AlarmsPanel).GetMethod(name, BindingFlags.NonPublic | BindingFlags.Instance)!
            .Invoke(panel, args)!;

    private static Compound Matter() => new(new Atom(1, 0, 0, 0, 7));
}
