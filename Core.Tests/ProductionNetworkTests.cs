// File: ProductionNetworkTests.cs
// Purpose: Integration tests for EE + CS to AP to CON production.
// Part of: Elemental Synthesis - Game Specification

using NUnit.Framework;
using ElementalSynthesis.Core;

namespace ElementalSynthesis.Core.Tests;

[TestFixture]
public class ProductionNetworkTests
{
    [Test]
    public void GameTick_StarterNetwork_TwoSeconds_StoresBaselineAtom()
    {
        var network = CreateNetwork();

        network.Tick.Tick(2);

        Assert.That(network.Container.Count, Is.EqualTo(1));
        Assert.That(TotalElectrons(network.Container.Items[0].Atoms[0].Atom), Is.EqualTo(1));
        Assert.That(network.Tick.AtomsProduced, Is.EqualTo(1));
    }

    [Test]
    public void GameTick_StarterNetwork_FractionalTicks_MatchWholeTick()
    {
        var network = CreateNetwork();

        for (var index = 0; index < 20; index++) network.Tick.Tick(0.1);

        Assert.That(network.Container.Count, Is.EqualTo(1));
        Assert.That(TotalElectrons(network.Container.Items[0].Atoms[0].Atom), Is.EqualTo(1));
    }

    [Test]
    public void GameTick_SingleSubstep_TransfersNucleusBeforeAndAtomAfterProduction()
    {
        var network = CreateNetwork();
        network.Stabilizer.ProductionRate = 10;
        network.Producer.ProductionRate = 10;

        network.Tick.Tick(0.1);

        Assert.That(network.Tick.AtomsProduced, Is.EqualTo(1));
        Assert.That(network.Producer.NucleusBuffer, Is.EqualTo(0));
        Assert.That(network.Producer.OutputBuffer, Is.EqualTo(0));
        Assert.That(network.Container.Count, Is.EqualTo(1));
    }

    [Test]
    public void GameTick_Transfers_TracksActivityForEveryConnection()
    {
        var network = CreateNetwork();

        network.Tick.Tick(2);

        Assert.That(network.Tick.TransferredByConnector, Has.Count.EqualTo(2));
        Assert.That(network.Tick.TransferredByConnector.Values, Is.EquivalentTo(new[] { 2, 1 }));
    }

    [Test]
    public void GameTick_UpgradedEmitterAndProducer_StoresTwoElectronAtom()
    {
        var network = CreateNetwork();
        network.Emitter.Upgrade();
        network.Producer.SetMaximumElectronsPerAtom(network.Emitter.MaximumAtomCharge);

        network.Tick.Tick(2);

        Assert.That(network.Container.Count, Is.EqualTo(1));
        Assert.That(TotalElectrons(network.Container.Items[0].Atoms[0].Atom), Is.GreaterThanOrEqualTo(1));
        Assert.That(TotalElectrons(network.Container.Items[0].Atoms[0].Atom), Is.LessThanOrEqualTo(2));
    }

    [Test]
    public void GameTick_UpgradedEmitter_CapsTotalElectrons()
    {
        var network = CreateNetwork();
        network.Emitter.Upgrade();
        network.Emitter.Upgrade();
        network.Producer.SetMaximumElectronsPerAtom(network.Emitter.MaximumAtomCharge);
        network.Emitter.ProductionRate = 2;

        network.Tick.Tick(2);

        Assert.That(network.Container.Count, Is.EqualTo(1));
        Assert.That(TotalElectrons(network.Container.Items[0].Atoms[0].Atom), Is.LessThanOrEqualTo(2));
    }

    [Test]
    public void GameTick_FullContainer_BackpressuresWithoutDroppingCompletedAtoms()
    {
        var network = CreateNetwork(capacity: 1);

        network.Tick.Tick(100);

        Assert.That(network.Container.Count, Is.EqualTo(1));
        Assert.That(network.Producer.OutputBuffer, Is.EqualTo(0));
        Assert.That(network.Container.IsFull, Is.True);
        Assert.That(network.Producer.State, Is.EqualTo(ComponentState.WaitingOutput));
        Assert.That(network.Tick.AtomsProduced, Is.EqualTo(1));
    }

    [Test]
    public void GameTick_FullContainer_DoesNotStarveAvailableAtomProcessor()
    {
        var emitter = new ElectronEmitter((-1, -2));
        var stabilizer = new CoreStabilizer((-1, 2));
        var producer = new AtomProducer((0, 0));
        var container = new MatterContainer((1, 0), capacity: 1);
        container.TryAdd(new Compound(new Atom(0, 0, 0, 0, 1)));
        var filter = new ElectronFilterComponent((-2, 0));
        var components = new Component[] { emitter, stabilizer, producer, container, filter };
        var connectors = new[]
        {
            new Connector(emitter.Position, PortSide.Bottom, producer.Position, PortSide.Top,
                new[] { (-1, -1), (0, -1) }),
            new Connector(stabilizer.Position, PortSide.Top, producer.Position, PortSide.Bottom,
                new[] { (-1, 1), (0, 1) }),
            new Connector(producer.Position, PortSide.Right, container.Position, PortSide.Left,
                Array.Empty<(int X, int Y)>()),
            new Connector(producer.Position, PortSide.Left, filter.Position, PortSide.Right,
                new[] { (-1, 0) })
        };
        var tick = new GameTick(components, mediator: null, connectors);

        tick.Tick(2);

        Assert.That(tick.AtomsProduced, Is.EqualTo(1));
        Assert.That(filter.PendingCount, Is.EqualTo(1));
        Assert.That(producer.OutputBuffer, Is.Zero);
        Assert.That(container.Count, Is.EqualTo(1));
    }

    [Test]
    public void GameTick_NucleusWithoutElectrons_DoesNotProduceAtom()
    {
        var stabilizer = new CoreStabilizer((0, -1));
        var producer = new AtomProducer((0, 0));
        var container = new MatterContainer((1, 0));
        var components = new Component[] { stabilizer, producer, container };
        var connectors = new[]
        {
            new Connector(stabilizer.Position, PortSide.Top, producer.Position, PortSide.Bottom,
                Array.Empty<(int X, int Y)>()),
            new Connector(producer.Position, PortSide.Right, container.Position, PortSide.Left,
                Array.Empty<(int X, int Y)>())
        };
        var tick = new GameTick(components, mediator: null, connectors);

        tick.Tick(2);

        Assert.That(producer.NucleusBuffer, Is.EqualTo(2));
        Assert.That(producer.OutputBuffer, Is.EqualTo(0));
        Assert.That(producer.WaitingReason, Is.EqualTo("Need EE"));
        Assert.That(container.Count, Is.EqualTo(0));
    }

    [Test]
    public void ConnectionRules_CSNucleus_CannotBypassAtomProducerIntoContainer()
    {
        var grid = new ComponentGrid();
        var stabilizer = new CoreStabilizer((0, 0));
        stabilizer.SetOutputSide(PortSide.Bottom);
        grid.TryPlace(stabilizer);
        grid.TryPlace(new MatterContainer((0, 1)));

        var connected = ConnectionRules.CanConnect(grid, Array.Empty<Connector>(),
            stabilizer.Position, PortSide.Bottom, (0, 1), PortSide.Top, out var error);

        Assert.That(connected, Is.False);
        Assert.That(error, Is.EqualTo("CON cannot accept output from CS: incompatible port types"));
    }

    [Test]
    public void GameTick_DisconnectedSources_DoNotCreateMatter()
    {
        var emitter = new ElectronEmitter((0, 0));
        var stabilizer = new CoreStabilizer((1, 0));
        var producer = new AtomProducer((2, 0));
        var tick = new GameTick(new Component[] { emitter, stabilizer, producer }, mediator: null, Array.Empty<Connector>());

        tick.Tick(1);

        Assert.That(producer.OutputBuffer, Is.EqualTo(0));
        Assert.That(stabilizer.BufferedNuclei, Is.EqualTo(0));
    }

    [Test]
    public void ElectronEmitter_Upgrade_IncreasesRateAndChargeLimitByOne()
    {
        var emitter = new ElectronEmitter((0, 0));

        Assert.That(emitter.Upgrade(), Is.True);
        Assert.That(emitter.UpgradeLevel, Is.EqualTo(2));
        Assert.That(emitter.ProductionRate, Is.EqualTo(2));
        Assert.That(emitter.MaximumAtomCharge, Is.EqualTo(2));
    }

    [TestCase(double.NaN)]
    [TestCase(double.PositiveInfinity)]
    [TestCase(-0.1)]
    [TestCase(601.0)]
    public void GameTick_InvalidElapsedTime_Throws(double elapsedSeconds)
    {
        var tick = new GameTick(Array.Empty<Component>(), mediator: null);

        Assert.Throws<ArgumentOutOfRangeException>(() => tick.Tick(elapsedSeconds));
    }

    [Test]
    public void ProductionComponents_InvalidRates_Throw()
    {
        var emitter = new ElectronEmitter((0, 0));
        var stabilizer = new CoreStabilizer((0, 0));
        var producer = new AtomProducer((0, 0));

        Assert.Throws<ArgumentOutOfRangeException>(() => emitter.ProductionRate = double.NaN);
        Assert.Throws<ArgumentOutOfRangeException>(() => stabilizer.ProductionRate = -1);
        Assert.Throws<ArgumentOutOfRangeException>(() => producer.ProductionRate = double.PositiveInfinity);
    }

    [Test]
    public void GameTick_ContainerOutput_MovesMatterToConnectedContainer()
    {
        var source = new MatterContainer((0, 0));
        var target = new MatterContainer((1, 0));
        source.TryAdd(new Compound(new Atom(1, 0, 0, 0, 7)));
        var components = new Component[] { source, target };
        var connectors = new[]
        {
            new Connector(source.Position, PortSide.Right, target.Position, PortSide.Left,
                Array.Empty<(int X, int Y)>())
        };
        var tick = new GameTick(components, mediator: null, connectors);

        tick.Tick(0.1);

        Assert.That(source.Count, Is.EqualTo(0));
        Assert.That(target.Count, Is.EqualTo(1));
    }

    [Test]
    public void GameTick_ContainerOutput_FeedsFilterWhenIdle()
    {
        var source = new MatterContainer((0, 0));
        var filter = new ElectronFilterComponent((1, 0));
        source.TryAdd(new Compound(new Atom(1, 0, 0, 0, 7)));
        var components = new Component[] { source, filter };
        var connectors = new[]
        {
            new Connector(source.Position, PortSide.Right, filter.Position, PortSide.Left,
                Array.Empty<(int X, int Y)>())
        };
        var tick = new GameTick(components, mediator: null, connectors);

        tick.Tick(0.1);

        Assert.That(source.Count, Is.EqualTo(0));
        Assert.That(filter.PendingCount, Is.EqualTo(1));
    }

    [Test]
    public void GameTick_ContainerOutput_FeedsEnhancerAndEnhancesAtom()
    {
        var source = new MatterContainer((0, 0));
        var enhancer = new EnhancerComponent((1, 0));
        var target = new MatterContainer((2, 0));
        for (var i = 0; i < EnhancerComponent.RequiredInputUnits; i++)
            source.TryAdd(new Compound(new Atom(3, 1, 0, 2, 7)));
        var components = new Component[] { source, enhancer, target };
        var connectors = new[]
        {
            new Connector(source.Position, PortSide.Right, enhancer.Position, PortSide.Left,
                Array.Empty<(int X, int Y)>()),
            new Connector(enhancer.Position, PortSide.Right, target.Position, PortSide.Left,
                Array.Empty<(int X, int Y)>())
        };
        var tick = new GameTick(components, mediator: null, connectors);

        tick.Tick(1);

        Assert.That(source.Count, Is.EqualTo(0));
        Assert.That(target.Count, Is.EqualTo(1));
        var atom = target.Items[0].Atoms[0].Atom;
        Assert.That(atom.Top, Is.EqualTo(4));
        Assert.That(atom.Right, Is.EqualTo(1));
        Assert.That(atom.Bottom, Is.EqualTo(0));
        Assert.That(atom.Left, Is.EqualTo(2));
        Assert.That(atom.NucleusNumber, Is.EqualTo(7));
    }

    [Test]
    public void GameTick_ContainerOutput_FeedsFuserAndFusesAtoms()
    {
        var source = new MatterContainer((0, 0));
        var fuser = new AtomicFuser((1, 0));
        var target = new MatterContainer((2, 0));
        source.TryAdd(new Compound(new Atom(1, 0, 0, 0, 5)));
        source.TryAdd(new Compound(new Atom(0, 0, 1, 0, 10)));
        var components = new Component[] { source, fuser, target };
        var connectors = new[]
        {
            new Connector(source.Position, PortSide.Right, fuser.Position, PortSide.Left,
                Array.Empty<(int X, int Y)>()),
            new Connector(fuser.Position, PortSide.Right, target.Position, PortSide.Left,
                Array.Empty<(int X, int Y)>())
        };
        var tick = new GameTick(components, mediator: null, connectors);

        tick.Tick(0.2);

        Assert.That(source.Count, Is.EqualTo(0));
        Assert.That(target.Count, Is.EqualTo(1));
        Assert.That(target.Items[0].Atoms.Count, Is.EqualTo(2));
        Assert.That(target.Items[0].Bonds.Count, Is.EqualTo(1));
    }

    [Test]
    public void GameTick_ContainerOutput_FeedsCompoundFuserAndFusesCompounds()
    {
        var source = new MatterContainer((0, 0));
        var fuser = new CompoundFuser((1, 0));
        var target = new MatterContainer((2, 0));
        var first = new Compound("*-*");
        first.Atoms.Add(new PositionedAtom(new Atom(2, 0, 0, 0, 5), 0, 0));
        first.Atoms.Add(new PositionedAtom(new Atom(0, 0, 0, 1, 5), 1, 0));
        first.Bonds.Add(new CompoundBond((0, 0), (1, 0), 1));
        var second = new Compound("*-*");
        second.Atoms.Add(new PositionedAtom(new Atom(0, 1, 2, 0, 10), 0, 0));
        second.Atoms.Add(new PositionedAtom(new Atom(0, 0, 0, 1, 10), 1, 0));
        second.Bonds.Add(new CompoundBond((0, 0), (1, 0), 1));
        source.TryAdd(first);
        source.TryAdd(second);
        var components = new Component[] { source, fuser, target };
        var connectors = new[]
        {
            new Connector(source.Position, PortSide.Right, fuser.Position, PortSide.Left,
                Array.Empty<(int X, int Y)>()),
            new Connector(fuser.Position, PortSide.Right, target.Position, PortSide.Left,
                Array.Empty<(int X, int Y)>())
        };
        var tick = new GameTick(components, mediator: null, connectors);

        tick.Tick(0.2);

        Assert.That(source.Count, Is.EqualTo(0));
        Assert.That(target.Count, Is.EqualTo(1));
        Assert.That(target.Items[0].Atoms.Count, Is.EqualTo(4));
        Assert.That(target.Items[0].Bonds.Count, Is.EqualTo(3));
    }

    private static Network CreateNetwork(int capacity = 50)
    {
        var emitter = new ElectronEmitter((-1, -2));
        var stabilizer = new CoreStabilizer((-1, 2));
        var producer = new AtomProducer((0, 0));
        var container = new MatterContainer((1, 0), capacity: capacity);
        var components = new Component[] { emitter, stabilizer, producer, container };
        var connectors = new[]
        {
            new Connector(emitter.Position, PortSide.Bottom, producer.Position, PortSide.Top,
                new[] { (-1, -1), (0, -1) }),
            new Connector(stabilizer.Position, PortSide.Top, producer.Position, PortSide.Bottom,
                new[] { (-1, 1), (0, 1) }),
            new Connector(producer.Position, PortSide.Right, container.Position, PortSide.Left,
                Array.Empty<(int X, int Y)>())
        };
        return new Network(emitter, stabilizer, producer, container, new GameTick(components, mediator: null, connectors));
    }

    private static int TotalElectrons(Atom atom) => atom.Top + atom.Right + atom.Bottom + atom.Left;

    private sealed record Network(ElectronEmitter Emitter, CoreStabilizer Stabilizer,
        AtomProducer Producer, MatterContainer Container, GameTick Tick);
}
