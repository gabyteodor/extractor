// File: ProductionStateTests.cs
// Purpose: Tests starter-state initialization and production commands.
// Part of: Elemental Synthesis - Game Specification

using NUnit.Framework;
using ElementalSynthesis.Core;
using ElementalSynthesis.Application.Services;
using ElementalSynthesis.Application.Handlers;

namespace ElementalSynthesis.Application.Tests;

[TestFixture]
public class ProductionStateTests
{
    [Test]
    public void GameStateService_StarterNetwork_HasFourComponentsAndThreeConnections()
    {
        var state = new GameStateService(includeStarterNetwork: true);

        Assert.That(state.Grid.Count, Is.EqualTo(4));
        Assert.That(state.Connectors, Has.Count.EqualTo(3));
        Assert.That(state.Grid.Components.OfType<ElectronEmitter>().Count(), Is.EqualTo(1));
        Assert.That(state.Grid.Components.OfType<CoreStabilizer>().Count(), Is.EqualTo(1));
        Assert.That(state.Grid.Components.OfType<AtomProducer>().Count(), Is.EqualTo(1));
        Assert.That(state.Grid.Components.OfType<MatterContainer>().Count(), Is.EqualTo(1));
    }

    [Test]
    public void GameStateService_AdvanceStarterNetwork_StoresAtomAndRaisesChanged()
    {
        var state = new GameStateService(includeStarterNetwork: true);
        var changed = 0;
        state.Changed += (_, _) => changed++;

        var processed = state.Advance(2);

        Assert.That(processed, Is.EqualTo(3));
        Assert.That(state.StoredAtomCount, Is.EqualTo(1));
        Assert.That(changed, Is.EqualTo(1));
    }

    [Test]
    public async Task ProductionCommands_UpgradeEmitterAndConfigureProducer()
    {
        var state = new GameStateService(includeStarterNetwork: true);
        var emitter = state.Grid.Components.OfType<ElectronEmitter>().Single();
        var producer = state.Grid.Components.OfType<AtomProducer>().Single();

        var upgrade = await new UpgradeElectronEmitterHandler(state).Handle(
            new UpgradeElectronEmitterCommand(emitter.Position.X, emitter.Position.Y), CancellationToken.None);
        var configure = await new ConfigureAtomProducerHandler(state).Handle(
            new ConfigureAtomProducerCommand(producer.Position.X, producer.Position.Y, 2), CancellationToken.None);
        state.Advance(2);

        Assert.That(upgrade.Success, Is.True);
        Assert.That(configure.Success, Is.True);
        Assert.That(producer.ElectronsPerAtom, Is.EqualTo(2));
        Assert.That(state.StoredAtomCount, Is.EqualTo(1));
        var atom = state.Grid.Components.OfType<MatterContainer>().Single().Items[0].Atoms[0].Atom;
        Assert.That((atom.Top, atom.Right, atom.Bottom, atom.Left), Is.EqualTo((2, 0, 0, 0)));
    }

    [Test]
    public async Task RunTickHandler_StarterNetwork_ProcessesActualComponents()
    {
        var state = new GameStateService(includeStarterNetwork: true);
        var handler = new RunTickHandler(state);

        var response = await handler.Handle(new RunTickCommand(2), CancellationToken.None);

        Assert.That(response.Success, Is.True);
        Assert.That(response.ComponentsProcessed, Is.EqualTo(3));
        Assert.That(state.StoredAtomCount, Is.EqualTo(1));
    }
}
