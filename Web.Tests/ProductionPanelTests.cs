// File: ProductionPanelTests.cs
// Purpose: Verifies live matter rendering and shared grid selection in the production inspector.
// Part of: Elemental Synthesis - Game Specification

using ElementalSynthesis.Application.Services;
using ElementalSynthesis.Core;
using ElementalSynthesis.Web.Components;
using ElementalSynthesis.Web.Services;
using MediatR;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.JSInterop;
using NUnit.Framework;

namespace ElementalSynthesis.Web.Tests;

[TestFixture]
public class ProductionPanelTests
{
    [Test]
    public async Task ProductionPanel_ContainerWithProducedAtom_RendersStoredAtom()
    {
        var state = new GameStateService(includeStarterNetwork: true);
        state.Advance(2);

        var html = await RenderPanel(state);

        Assert.That(html, Does.Contain("1 / 50 items"));
        Assert.That(html, Does.Match(@"1\[\d,\d,\d,\d\]"));
        Assert.That(html, Does.Contain("Compound with 1 atom and 0 bonds."));
    }

    [Test]
    public async Task ProductionPanel_ContainerWithDuplicateAtoms_RendersOnceWithCountBadge()
    {
        var state = new GameStateService(includeStarterNetwork: true);
        var container = state.Grid.GetAt(1, 0) as MatterContainer;
        Assert.That(container, Is.Not.Null);

        // Add three identical single-atom compounds to the container.
        for (int i = 0; i < 3; i++)
        {
            container!.TryAdd(new Compound(new Atom(1, 0, 0, 0, 17)));
        }

        var html = await RenderPanel(state);

        // Count reflects all stored items (3 added).
        Assert.That(html, Does.Contain("3 / 50 items"));
        // Only one item row is shown, with a count badge.
        Assert.That(html, Does.Contain("17[1,0,0,0]"));
        Assert.That(html, Does.Contain("× 3"));
        Assert.That(html, Does.Not.Contain("Showing the 2 newest"));
    }

    [Test]
    public async Task ProductionPanel_FullContainer_RendersMoveToInventoryButton()
    {
        var state = new GameStateService();
        var container = new MatterContainer((0, 0), capacity: 1);
        container.TryAdd(new Compound(new Atom(4, 0, 0, 0, 5)));
        state.Grid.TryPlace(container);

        var html = await RenderPanel(state, (0, 0));

        Assert.That(html, Does.Contain("Move to inventory"));
        Assert.That(html, Does.Contain("1 / 1 items"));
        // The action sits above the compound preview, not below it.
        Assert.That(html.IndexOf("Move to inventory"), Is.LessThan(html.IndexOf("Compound with 1 atom")));
    }

    [Test]
    public async Task ProductionPanel_LockedFullContainer_DoesNotRenderMoveButton()
    {
        var state = new GameStateService();
        var container = new MatterContainer((0, 0), capacity: 1) { IsLocked = true };
        container.TryAdd(new Compound(new Atom(4, 0, 0, 0, 5)));
        state.Grid.TryPlace(container);

        var html = await RenderPanel(state, (0, 0));

        Assert.That(html, Does.Contain("1 / 1 items"));
        Assert.That(html, Does.Not.Contain("Move to inventory"));
    }

    [Test]
    public async Task ProductionPanel_PartiallyFilledContainer_DoesNotRenderMoveButton()
    {
        var state = new GameStateService();
        var container = new MatterContainer((0, 0), capacity: 2);
        container.TryAdd(new Compound(new Atom(4, 0, 0, 0, 5)));
        state.Grid.TryPlace(container);

        var html = await RenderPanel(state, (0, 0));

        Assert.That(html, Does.Not.Contain("Move to inventory"));
    }

    [Test]
    public async Task ProductionPanel_SharedGridPosition_RendersSelectedProducer()
    {
        var state = new GameStateService(includeStarterNetwork: true);

        var html = await RenderPanel(state, (0, 0));

        Assert.That(html, Does.Contain("Max electrons"));
        Assert.That(html, Does.Contain("value=\"0:0\""));
        Assert.That(html, Does.Contain("Atom Producer (0, 0)"));
        Assert.That(html, Does.Not.Contain("/ 50 items"));
    }

    [Test]
    public async Task ProductionPanel_Enhancer_RendersTemplatePreview()
    {
        var state = new GameStateService();
        var enhancer = new EnhancerComponent((0, 0));
        enhancer.EnqueueInput(new Atom(3, 1, 0, 2, 7));
        state.Grid.TryPlace(enhancer);

        var html = await RenderPanel(state, (0, 0));

        Assert.That(html, Does.Contain("Template"));
        Assert.That(html, Does.Contain("1 / 10"));
        Assert.That(html, Does.Contain("Atom 7."));
    }

    [Test]
    public async Task ProductionPanel_CompoundNumberFilter_RendersConditionControls()
    {
        var state = new GameStateService();
        state.Grid.TryPlace(new CompoundNumberFilter((0, 0)) { Mode = "exact", Value = 7 });

        var html = await RenderPanel(state, (0, 0));

        Assert.That(html, Does.Contain("Compound Number Filter"));
        Assert.That(html, Does.Contain("Processing time"));
        Assert.That(html, Does.Contain("Upgrade time reduction"));
    }

    [Test]
    public async Task ProductionPanel_CompoundShapeFilter_RendersSkeletonEditor()
    {
        var state = new GameStateService();
        state.Grid.TryPlace(new CompoundShapeFilter((0, 0)));

        var html = await RenderPanel(state, (0, 0));

        Assert.That(html, Does.Contain("Match mode"));
        Assert.That(html, Does.Contain("Expand"));
        Assert.That(html, Does.Contain("Click a line between two atoms to draw a link."));
        Assert.That(html, Does.Contain("shape-edge vertical"));
    }

    [Test]
    public async Task ProductionPanel_AtomCollider_RendersProcessingSummary()
    {
        var state = new GameStateService();
        state.Grid.TryPlace(new AtomColliderComponent((0, 0)));

        var html = await RenderPanel(state, (0, 0));

        Assert.That(html, Does.Contain("Atom Collider"));
        Assert.That(html, Does.Contain("Processing time"));
        Assert.That(html, Does.Contain("10.00 s"));
        Assert.That(html, Does.Contain("Input atoms"));
        Assert.That(html, Does.Contain("Upgrade time reduction"));
    }

    [Test]
    public async Task ProductionPanel_CompoundEnricher_RendersSuccessChance()
    {
        var state = new GameStateService();
        state.Grid.TryPlace(new CompoundEnricher((0, 0)) { SuccessChanceLevel = 5 });

        var html = await RenderPanel(state, (0, 0));

        Assert.That(html, Does.Contain("Compound Enricher"));
        Assert.That(html, Does.Contain("Success chance"));
        Assert.That(html, Does.Contain("55%"));
        Assert.That(html, Does.Contain("Upgrade success chance"));
    }

    [Test]
    public async Task ProductionPanel_Splitter_RendersQueueCounts()
    {
        var state = new GameStateService();
        var splitter = new SplitterComponent((0, 0));
        splitter.EnqueueInput(new Compound(new Atom(0, 0, 0, 0, 1)));
        splitter.EnqueueInput(new Compound(new Atom(0, 0, 0, 0, 2)));
        state.Grid.TryPlace(splitter);

        var html = await RenderPanel(state, (0, 0));

        Assert.That(html, Does.Contain("Splitter"));
        Assert.That(html, Does.Contain("Output queued (first / second)"));
        Assert.That(html, Does.Contain("1 / 1"));
    }

    [Test]
    public async Task ProductionPanel_CompoundSplitter_RendersQueueCountsAndPieces()
    {
        var state = new GameStateService();
        var splitter = new CompoundSplitter((0, 0));
        splitter.EnqueueInput(BuildChain(3));
        state.Grid.TryPlace(splitter);

        var html = await RenderPanel(state, (0, 0));

        Assert.That(html, Does.Contain("Compound Splitter"));
        Assert.That(html, Does.Contain("Output queued (piece 1 / piece 2)"));
        Assert.That(html, Does.Contain("1 / 1"));
        Assert.That(html, Does.Contain("Last piece 1"));
        Assert.That(html, Does.Contain("Last piece 2"));
    }

    [Test]
    public async Task ProductionPanel_LinkEnhancer_RendersProcessingSummary()
    {
        var state = new GameStateService();
        state.Grid.TryPlace(new LinkEnhancer((0, 0)));

        var html = await RenderPanel(state, (0, 0));

        Assert.That(html, Does.Contain("Link Enhancer"));
        Assert.That(html, Does.Contain("Processing time"));
        Assert.That(html, Does.Contain("In flight / Output queued"));
        Assert.That(html, Does.Contain("Upgrade time reduction"));
    }

    [Test]
    public async Task ProductionPanel_CompoundEnhancer_RendersSummaryCurrentAndLastPreview()
    {
        var state = new GameStateService();
        var enhancer = new CompoundEnhancer((0, 0));
        var sourceCompound = new Compound("*-*");
        sourceCompound.Atoms.Add(new PositionedAtom(new Atom(0, 1, 0, 0, 5), 0, 0));
        sourceCompound.Atoms.Add(new PositionedAtom(new Atom(0, 3, 0, 1, 6), 1, 0));
        sourceCompound.Bonds.Add(new CompoundBond((0, 0), (1, 0), 1));
        enhancer.EnqueueInput(sourceCompound);
        enhancer.EnqueueInput(new Atom(0, 0, 0, 3, 7));
        enhancer.Update(CompoundEnhancer.BaseProcessingTimeSeconds);
        enhancer.EnqueueInput(new Compound("*-*")
        {
            Atoms = new List<PositionedAtom>
            {
                new(new Atom(0, 1, 0, 0, 5), 0, 0),
                new(new Atom(0, 3, 0, 1, 6), 1, 0)
            },
            Bonds = new List<CompoundBond> { new((0, 0), (1, 0), 1) }
        });
        enhancer.EnqueueInput(new Atom(0, 0, 0, 2, 9));
        enhancer.Update(CompoundEnhancer.BaseProcessingTimeSeconds);
        state.Grid.TryPlace(enhancer);

        var html = await RenderPanel(state, (0, 0));

        Assert.That(html, Does.Contain("Compound Enhancer"));
        Assert.That(html, Does.Contain("Processing time"));
        Assert.That(html, Does.Contain("1.00 s"));
        Assert.That(html, Does.Contain("Current compound"));
        Assert.That(html, Does.Contain("Compound with 2 atoms and 1 bond."));
        Assert.That(html, Does.Contain("Last enhanced"));
        Assert.That(html, Does.Contain("Compound with 3 atoms and 2 bonds."));
    }

    [Test]
    public async Task ProductionPanel_InertFilter_RendersRoutingDescription()
    {
        var state = new GameStateService();
        state.Grid.TryPlace(new CompoundInertFilter((0, 0)));

        var html = await RenderPanel(state, (0, 0));

        Assert.That(html, Does.Contain("Compound Inert Filter"));
        Assert.That(html, Does.Contain("Inert compounds (no open links) go to success"));
    }

    [Test]
    public async Task ProductionPanel_CompoundShapeFilter_PreviewAlwaysContainsOrigin()
    {
        var state = new GameStateService();
        var filter = new CompoundShapeFilter((0, 0));
        filter.SetLinks(new[] { new ShapeLink((10, 10), (11, 10)) });
        state.Grid.TryPlace(filter);

        var html = await RenderPanel(state, (0, 0));

        Assert.That(html, Does.Contain("shape-node origin"));
    }

    [Test]
    public async Task ProductionPanel_EmptyContainer_DoesNotRenderPurgeButton()
    {
        var state = new GameStateService();
        state.Grid.TryPlace(new MatterContainer((0, 0)));

        var html = await RenderPanel(state, (0, 0));

        Assert.That(html, Does.Not.Contain("Purge"));
    }

    [Test]
    public async Task ProductionPanel_ContainerWithItems_RendersPurgeButton()
    {
        var state = new GameStateService();
        var container = new MatterContainer((0, 0), capacity: 2);
        container.TryAdd(new Compound(new Atom(4, 0, 0, 0, 5)));
        state.Grid.TryPlace(container);

        var html = await RenderPanel(state, (0, 0));

        Assert.That(html, Does.Contain("Purge 1 item(s)"));
    }

    [Test]
    public async Task ProductionPanel_Rotator_RendersLastItemProcessedAndTimeAgo()
    {
        var state = new GameStateService();
        var rotator = new RotatorComponent((0, 0));
        rotator.EnqueueInput(new Atom(1, 2, 3, 4, 7));
        state.Grid.TryPlace(rotator);

        var html = await RenderPanel(state, (0, 0));

        Assert.That(html, Does.Contain("Last item processed"));
        Assert.That(html, Does.Match(@"\d+s ago"));
    }

    [Test]
    public async Task ProductionPanel_SelectedComponent_RendersLogButton()
    {
        var state = new GameStateService();
        state.Grid.TryPlace(new RotatorComponent((0, 0)));
        var html = await RenderPanel(state, (0, 0));

        Assert.That(html, Does.Contain("production-log-button"));
        Assert.That(html, Does.Contain("📜"));
    }

    [Test]
    public async Task ProductionPanel_Expanded_RendersCollapseToggleAndContent()
    {
        var state = new GameStateService();
        state.Grid.TryPlace(new RotatorComponent((0, 0)));

        var html = await RenderPanel(state, (0, 0), collapsed: false);

        Assert.Multiple(() =>
        {
            Assert.That(html, Does.Contain("aria-expanded=\"true\""));
            Assert.That(html, Does.Contain("Collapse production panel"));
            Assert.That(html, Does.Contain("Inspect production component"));
        });
    }

    [Test]
    public async Task ProductionPanel_Collapsed_RendersHeaderOnly()
    {
        var state = new GameStateService();
        state.Grid.TryPlace(new RotatorComponent((0, 0)));

        var html = await RenderPanel(state, (0, 0), collapsed: true);

        Assert.Multiple(() =>
        {
            Assert.That(html, Does.Contain("production-panel collapsed"));
            Assert.That(html, Does.Contain("aria-expanded=\"false\""));
            Assert.That(html, Does.Contain("Expand production panel"));
            Assert.That(html, Does.Contain(">Production</button>"));
            Assert.That(html, Does.Contain("panel-title-button"));
            Assert.That(html, Does.Not.Contain("Inspect production component"));
            Assert.That(html, Does.Not.Contain("production-selector"));
        });
    }

    [Test]
    public async Task ProductionPanel_ToggleCollapsed_RaisesChangedCallback()
    {
        var panel = new ProductionPanel();
        bool? raised = null;
        typeof(ProductionPanel)
            .GetProperty(nameof(ProductionPanel.CollapsedChanged))!
            .SetValue(panel, EventCallback.Factory.Create<bool>(new object(), value => raised = value));
        typeof(ProductionPanel)
            .GetProperty(nameof(ProductionPanel.Collapsed))!
            .SetValue(panel, false);

        await (Task)typeof(ProductionPanel)
            .GetMethod("ToggleCollapsedAsync", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)!
            .Invoke(panel, null)!;

        Assert.That(raised, Is.True);
    }

    private static Compound BuildChain(int length)
    {
        var compound = new Compound("*-*");
        for (var index = 0; index < length; index++)
            compound.Atoms.Add(new PositionedAtom(new Atom(0, 1, 0, 1, index + 1), index, 0));
        for (var index = 0; index < length - 1; index++)
            compound.Bonds.Add(new CompoundBond((index, 0), (index + 1, 0), 1));
        return compound;
    }

    private static async Task<string> RenderPanel(
        GameStateService state,
        (int X, int Y)? selectedPosition = null,
        bool collapsed = false)
    {
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddSingleton(state);
        services.AddSingleton<IJSRuntime>(new NoopJsRuntime());
        services.AddSingleton(new GameSettings());
        services.AddMediatR(configuration => configuration.RegisterServicesFromAssembly(typeof(GameStateService).Assembly));
        await using var provider = services.BuildServiceProvider();
        await using var renderer = new HtmlRenderer(provider, provider.GetRequiredService<ILoggerFactory>());

        return await renderer.Dispatcher.InvokeAsync(async () =>
        {
            var values = new Dictionary<string, object?>
            {
                [nameof(ProductionPanel.Collapsed)] = collapsed
            };
            if (selectedPosition is not null)
            {
                values[nameof(ProductionPanel.SelectedPosition)] = selectedPosition;
            }

            var output = await renderer.RenderComponentAsync<ProductionPanel>(
                ParameterView.FromDictionary(values));
            return output.ToHtmlString();
        });
    }
}
