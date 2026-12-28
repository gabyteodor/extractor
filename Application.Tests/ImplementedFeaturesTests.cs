using NUnit.Framework;
using ElementalSynthesis.Core;
using ElementalSynthesis.Application.Handlers;
using ElementalSynthesis.Application.Services;

namespace ElementalSynthesis.Application.Tests;

public class ImplementedFeaturesTests
{
    [Test]
    public void GameStateService_TryUpgradeAtomAcceleratorTime_UpdatesComponent()
    {
        var state = new GameStateService { Money = 100 };
        var aa = new AtomAcceleratorComponent((0, 0));
        state.Grid.TryPlace(aa);

        Assert.That(state.TryUpgradeAtomAcceleratorTime(out var error), Is.True);
        Assert.That(error, Is.Null);
        Assert.That(aa.TimeReductionLevel, Is.EqualTo(1));
    }

    [Test]
    public void GameStateService_TryUpgradeAtomColliderTime_UpdatesComponent()
    {
        var state = new GameStateService { Money = 100 };
        var ac = new AtomColliderComponent((0, 0));
        state.Grid.TryPlace(ac);

        Assert.That(state.TryUpgradeAtomColliderTime(out var error), Is.True);
        Assert.That(error, Is.Null);
        Assert.That(ac.TimeReductionLevel, Is.EqualTo(1));
    }

    [Test]
    public async Task UpgradeAtomColliderTimeHandler_UpgradesPlacedCollider()
    {
        var state = new GameStateService { Money = 100 };
        var ac = new AtomColliderComponent((0, 0));
        state.Grid.TryPlace(ac);

        var response = await new UpgradeAtomColliderTimeHandler(state).Handle(
            new UpgradeAtomColliderTimeCommand(), CancellationToken.None);

        Assert.That(response.Success, Is.True);
        Assert.That(response.NewLevel, Is.EqualTo(1));
        Assert.That(ac.TimeReductionLevel, Is.EqualTo(1));
        Assert.That(state.Money, Is.EqualTo(50));
    }

    [Test]
    public void GameStateService_TryConfigureRotator_UpdatesDirection()
    {
        var state = new GameStateService();
        var rotator = new RotatorComponent((0, 0));
        state.Grid.TryPlace(rotator);

        Assert.That(state.TryConfigureRotator((0, 0), "counterclockwise", out var error), Is.True);
        Assert.That(error, Is.Null);
        Assert.That(rotator.Direction, Is.EqualTo("counterclockwise"));
    }

    [Test]
    public void GameStateService_ConfigureCoreStabilizerOutputSide_MovesSingleOutput()
    {
        var state = new GameStateService();
        var stabilizer = new CoreStabilizer((0, 0));
        state.Grid.TryPlace(stabilizer);

        Assert.That(state.TryConfigureCoreStabilizerOutputSide((0, 0), PortSide.Right, out var error), Is.True);
        Assert.That(error, Is.Null);
        Assert.That(stabilizer.OutputSide, Is.EqualTo(PortSide.Right));
        Assert.That(stabilizer.Outputs.Right, Is.EqualTo(1));
        Assert.That(stabilizer.Outputs.Top, Is.EqualTo(0));
    }

    [Test]
    public void GameStateService_ConfigureCoreStabilizerOutputSide_RejectsWhileConnected()
    {
        var state = new GameStateService();
        var stabilizer = new CoreStabilizer((0, 0));
        state.Grid.TryPlace(stabilizer);
        state.AddConnector(new Connector(
            stabilizer.Position, PortSide.Top, (1, 0), PortSide.Left,
            Array.Empty<(int X, int Y)>()));

        Assert.That(state.TryConfigureCoreStabilizerOutputSide((0, 0), PortSide.Right, out var error), Is.False);
        Assert.That(error, Is.EqualTo("Remove the connector from the Core Stabilizer first."));
        Assert.That(stabilizer.OutputSide, Is.EqualTo(PortSide.Top));
    }

    [Test]
    public void GameStateService_ConfigureCoreStabilizerOutputSide_RejectsConnectorOnAnotherSide()
    {
        var state = new GameStateService();
        var stabilizer = new CoreStabilizer((0, 0));
        state.Grid.TryPlace(stabilizer);
        state.AddConnector(new Connector(
            stabilizer.Position, PortSide.Right, (1, 0), PortSide.Left,
            Array.Empty<(int X, int Y)>()));

        Assert.That(state.TryConfigureCoreStabilizerOutputSide((0, 0), PortSide.Bottom, out var error), Is.False);
        Assert.That(error, Is.EqualTo("Remove the connector from the Core Stabilizer first."));
        Assert.That(stabilizer.OutputSide, Is.EqualTo(PortSide.Top));
    }

    [Test]
    public void GameStateService_ApplyPurchasedTechEffects_SyncsLevelsAndInventory()
    {
        var state = new GameStateService();
        var ef = new ElectronFilterComponent((0, 0));
        var nf = new NucleusFilterComponent((1, 0));
        var aa = new AtomAcceleratorComponent((2, 0));
        var ac = new AtomColliderComponent((6, 0));
        var cnf = new CompoundNumberFilter((4, 0));
        var le = new LinkEnhancer((5, 0));
        var ce = new CompoundEnricher((7, 0));
        var container = new MatterContainer((3, 0));
        state.Grid.TryPlace(ef);
        state.Grid.TryPlace(nf);
        state.Grid.TryPlace(aa);
        state.Grid.TryPlace(ac);
        state.Grid.TryPlace(cnf);
        state.Grid.TryPlace(le);
        state.Grid.TryPlace(ce);
        state.Grid.TryPlace(container);

        state.TechTree.GetNode("ef_time_reduction")!.CurrentLevel = 3;
        state.TechTree.GetNode("nf_time_reduction")!.CurrentLevel = 2;
        state.TechTree.GetNode("aa_time_reduction")!.CurrentLevel = 1;
        state.TechTree.GetNode("ac_time_reduction")!.CurrentLevel = 3;
        state.TechTree.GetNode("cf_time_reduction")!.CurrentLevel = 2;
        state.TechTree.GetNode("ce_success")!.CurrentLevel = 4;
        state.TechTree.GetNode("container_capacity")!.CurrentLevel = 2;
        state.TechTree.GetNode("inventory11")!.IsPurchased = true;
        state.TechTree.GetNode("inventory12")!.IsPurchased = true;

        state.ApplyPurchasedTechEffects();

        Assert.That(ef.TimeReductionLevel, Is.EqualTo(3));
        Assert.That(nf.TimeReductionLevel, Is.EqualTo(2));
        Assert.That(aa.TimeReductionLevel, Is.EqualTo(1));
        Assert.That(ac.TimeReductionLevel, Is.EqualTo(3));
        Assert.That(cnf.TimeReductionLevel, Is.EqualTo(2));
        Assert.That(le.TimeReductionLevel, Is.EqualTo(2));
        Assert.That(ce.TimeReductionLevel, Is.EqualTo(2));
        Assert.That(ce.SuccessChanceLevel, Is.EqualTo(4));
        Assert.That(ce.SuccessChancePercent, Is.EqualTo(54));
        Assert.That(container.Capacity, Is.EqualTo(70));
        Assert.That(state.Inventory.Slots.Length, Is.EqualTo(12));
    }

    [Test]
    public void GameStateService_TryUpgradeCompoundEnricherSuccess_UpdatesComponent()
    {
        var state = new GameStateService { Money = 100 };
        var ce = new CompoundEnricher((0, 0));
        state.Grid.TryPlace(ce);

        Assert.That(state.TryUpgradeCompoundEnricherSuccess(out var error), Is.True);
        Assert.That(error, Is.Null);
        Assert.That(ce.SuccessChanceLevel, Is.EqualTo(1));
        Assert.That(ce.SuccessChancePercent, Is.EqualTo(51));
    }

    [Test]
    public async Task UpgradeCompoundEnricherSuccessHandler_UpgradesPlacedEnricher()
    {
        var state = new GameStateService { Money = 100 };
        var ce = new CompoundEnricher((0, 0));
        state.Grid.TryPlace(ce);

        var response = await new UpgradeCompoundEnricherSuccessHandler(state).Handle(
            new UpgradeCompoundEnricherSuccessCommand(), CancellationToken.None);

        Assert.That(response.Success, Is.True);
        Assert.That(response.NewLevel, Is.EqualTo(1));
        Assert.That(ce.SuccessChanceLevel, Is.EqualTo(1));
        Assert.That(state.Money, Is.EqualTo(50));
    }

    [Test]
    public async Task ResearchTechHandler_TimeReduction_AppliesToPlacedFilter()
    {
        var state = new GameStateService { Money = 1000 };
        var filter = new ElectronFilterComponent((0, 0));
        state.Grid.TryPlace(filter);

        var response = await new ResearchTechHandler(state).Handle(
            new ResearchTechCommand("ef_time_reduction"), CancellationToken.None);

        Assert.That(response.Success, Is.True);
        Assert.That(filter.TimeReductionLevel, Is.EqualTo(1));
    }

    [Test]
    public async Task PlaceComponentHandler_PlacedFilter_InheritsTechTimeReduction()
    {
        var state = new GameStateService { Money = 100000 };
        state.TechTree.GetNode("ef_time_reduction")!.CurrentLevel = 4;
        var handler = new PlaceComponentHandler(state);

        var response = await handler.Handle(new PlaceComponentCommand("EF", 5, 5), CancellationToken.None);

        Assert.That(response.Success, Is.True);
        Assert.That(((ElectronFilterComponent)state.Grid.GetAt(5, 5)!).TimeReductionLevel, Is.EqualTo(4));
    }

    [Test]
    public async Task PlaceComponentHandler_CompoundFilter_CreatesRuntimeComponent()
    {
        var state = new GameStateService { Money = 100000 };
        var handler = new PlaceComponentHandler(state);

        var response = await handler.Handle(new PlaceComponentCommand("CNF", 5, 5), CancellationToken.None);

        Assert.That(response.Success, Is.True);
        Assert.That(state.Grid.GetAt(5, 5), Is.InstanceOf<CompoundNumberFilter>());
    }
}
