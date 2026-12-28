// File: PowerUpServiceTests.cs
// Purpose: Integration tests for power-up activation, effects, rewards and persistence.
// Part of: Elemental Synthesis - Game Specification

using System.Linq;
using System.Threading;
using ElementalSynthesis.Application.Handlers;
using ElementalSynthesis.Application.Services;
using ElementalSynthesis.Core;
using NUnit.Framework;

namespace ElementalSynthesis.Application.Tests;

[TestFixture]
public class PowerUpServiceTests
{
    [Test]
    public void ActivatePowerUp_GlobalTimed_UsesGameLoopSecondsAndExpires()
    {
        var state = new GameStateService();
        state.PowerUps.Owned.Add(new PowerUpItem { Type = PowerUpType.Useless, Tier = PowerUpTier.Small });

        var activated = state.TryActivatePowerUp(0, out var requiresTarget, out var error);

        Assert.Multiple(() =>
        {
            Assert.That(activated, Is.True);
            Assert.That(requiresTarget, Is.False);
            Assert.That(error, Is.Null);
            Assert.That(state.PowerUps.Owned, Is.Empty);
            Assert.That(state.PowerUps.Active, Has.Count.EqualTo(1));
            Assert.That(state.PowerUps.Active[0].RemainingSeconds, Is.EqualTo(120));
            Assert.That(state.IsPowerUpActive(PowerUpType.Useless), Is.True);
        });

        state.Advance(119);
        Assert.That(state.IsPowerUpActive(PowerUpType.Useless), Is.True);
        state.Advance(2);
        Assert.That(state.IsPowerUpActive(PowerUpType.Useless), Is.False);
        Assert.That(state.PowerUps.Active, Is.Empty);
    }

    [Test]
    public void ActivatePowerUp_SameTypeActive_IsBlockedUntilEffectEnds()
    {
        var state = new GameStateService();
        state.PowerUps.Owned.Add(new PowerUpItem { Type = PowerUpType.Useless, Tier = PowerUpTier.Small });
        state.PowerUps.Owned.Add(new PowerUpItem { Type = PowerUpType.Useless, Tier = PowerUpTier.Big });

        Assert.That(state.TryActivatePowerUp(0, out _, out _), Is.True);
        Assert.That(state.TryActivatePowerUp(0, out _, out var error), Is.False);
        Assert.That(error, Does.Contain("already active"));
        Assert.That(state.PowerUps.Owned, Has.Count.EqualTo(1));

        state.Advance(121);
        Assert.That(state.TryActivatePowerUp(0, out _, out _), Is.True);
        Assert.That(state.PowerUps.Active[0].Tier, Is.EqualTo(PowerUpTier.Big));
        Assert.That(state.PowerUps.Active[0].RemainingSeconds, Is.EqualTo(240));
    }

    [Test]
    public void TargetedPowerUp_RequiresValidTargetAndConsumesOnlyOnSuccess()
    {
        var state = new GameStateService();
        state.Grid.TryPlace(new AtomProducer((2, 3)));
        state.Grid.TryPlace(new LinkEnhancer((4, 4)));
        state.PowerUps.Owned.Add(new PowerUpItem
        {
            Type = PowerUpType.StableProduction,
            Tier = PowerUpTier.Small,
            Payload = PowerUpPayloads.EncodeStableBlueprint(new Atom(1, 2, 0, 0, 10))
        });

        Assert.That(state.TryActivatePowerUp(0, out var requiresTarget, out _), Is.True);
        Assert.That(requiresTarget, Is.True);
        Assert.That(state.PowerUps.Owned, Has.Count.EqualTo(1));
        Assert.That(state.PendingPowerUpActivation, Is.Not.Null);

        Assert.That(state.TrySelectPowerUpTarget(9, 9, out _), Is.False);
        Assert.That(state.PendingPowerUpActivation, Is.Not.Null);
        Assert.That(state.PowerUps.Owned, Has.Count.EqualTo(1));

        Assert.That(state.TrySelectPowerUpTarget(4, 4, out var wrongTypeError), Is.False);
        Assert.That(wrongTypeError, Does.Contain("Atom Producer"));
        Assert.That(state.PendingPowerUpActivation, Is.Not.Null);

        Assert.That(state.TrySelectPowerUpTarget(2, 3, out var error), Is.True);
        Assert.Multiple(() =>
        {
            Assert.That(error, Is.Null);
            Assert.That(state.PowerUps.Owned, Is.Empty);
            Assert.That(state.PendingPowerUpActivation, Is.Null);
            Assert.That(state.PowerUps.Active, Has.Count.EqualTo(1));
            Assert.That(state.PowerUps.Active[0].Target, Is.EqualTo(PowerUpTarget.OnGrid(2, 3)));
        });
    }

    [Test]
    public void TargetedPowerUp_OnlyOneTargetedBuffPerComponent()
    {
        var state = new GameStateService();
        state.Grid.TryPlace(new AtomProducer((1, 1)));
        state.PowerUps.Owned.Add(new PowerUpItem
        {
            Type = PowerUpType.StableProduction,
            Tier = PowerUpTier.Small,
            Payload = PowerUpPayloads.EncodeStableBlueprint(new Atom(1, 0, 0, 0, 5))
        });
        state.PowerUps.Owned.Add(new PowerUpItem
        {
            Type = PowerUpType.SideOdds,
            Tier = PowerUpTier.Small,
            Payload = PowerUpPayloads.EncodeSideOdds(0, 2)
        });

        Assert.That(state.TryActivatePowerUp(0, out _, out _), Is.True);
        Assert.That(state.TrySelectPowerUpTarget(1, 1, out _), Is.True);
        Assert.That(state.TryActivatePowerUp(0, out _, out _), Is.True);
        Assert.That(state.TrySelectPowerUpTarget(1, 1, out var error), Is.False);
        Assert.That(error, Does.Contain("targeted power-up"));
        Assert.That(state.PowerUps.Owned, Has.Count.EqualTo(1));
    }

    [Test]
    public async Task TargetedPowerUp_MoveStoresPausesTimerRestoreResumesAndRemoveCancels()
    {
        var state = new GameStateService();
        state.Grid.TryPlace(new AtomProducer((1, 1)));
        state.PowerUps.Owned.Add(new PowerUpItem { Type = PowerUpType.Overcharge, Tier = PowerUpTier.Small });
        Assert.That(state.TryActivatePowerUp(0, out _, out _), Is.True);
        Assert.That(state.TrySelectPowerUpTarget(1, 1, out _), Is.True);
        var active = state.PowerUps.Active.Single();

        var moveHandler = new MoveComponentHandler(state);
        var move = await moveHandler.Handle(new MoveComponentCommand(1, 1, 2, 2), CancellationToken.None);
        Assert.That(move.Success, Is.True);
        Assert.That(active.Target, Is.EqualTo(PowerUpTarget.OnGrid(2, 2)));

        state.Advance(30);
        Assert.That(active.RemainingSeconds, Is.EqualTo(90).Within(0.01));

        var storeHandler = new StoreComponentsHandler(state);
        var stored = await storeHandler.Handle(
            new StoreComponentsCommand(new[] { (2, 2) }), CancellationToken.None);
        Assert.That(stored.Success, Is.True);
        Assert.That(active.Target, Is.EqualTo(PowerUpTarget.InInventory(0)));

        state.Advance(30);
        Assert.That(active.RemainingSeconds, Is.EqualTo(90).Within(0.01),
            "Timed targeted effects pause while their target is stored in inventory.");

        var restoreHandler = new RestoreComponentHandler(state);
        var restore = await restoreHandler.Handle(new RestoreComponentCommand(0), CancellationToken.None);
        Assert.That(restore.Success, Is.True);
        Assert.That(active.Target, Is.EqualTo(PowerUpTarget.OnGrid(restore.X, restore.Y)));

        state.Advance(10);
        Assert.That(active.RemainingSeconds, Is.EqualTo(80).Within(0.01));

        var removeHandler = new RemoveComponentHandler(state);
        var removed = await removeHandler.Handle(
            new RemoveComponentCommand(restore.X, restore.Y), CancellationToken.None);
        Assert.That(removed.Success, Is.True);
        Assert.That(state.PowerUps.Active, Is.Empty);
    }

    [Test]
    public void MagicGnomes_AutoMovesFullLockedContainerConsumesChargeAndStopsWhenInventoryFull()
    {
        var state = new GameStateService();
        state.PowerUps.Owned.Add(new PowerUpItem { Type = PowerUpType.MagicGnomes, Tier = PowerUpTier.Small });
        Assert.That(state.TryActivatePowerUp(0, out _, out _), Is.True);
        var gnomes = state.PowerUps.Active.Single();
        Assert.That(gnomes.ChargesRemaining, Is.EqualTo(30));

        var container = FullContainer((3, 3), capacity: 2);
        container.IsLocked = true;
        state.Grid.TryPlace(container);

        state.Advance(0.1);

        Assert.Multiple(() =>
        {
            Assert.That(state.Grid.GetAt(3, 3), Is.Null);
            Assert.That(state.Inventory.GetComponent(0), Is.SameAs(container));
            Assert.That(gnomes.ChargesRemaining, Is.EqualTo(29));
            Assert.That(state.PowerUps.FullContainerMoves, Is.EqualTo(1));
        });

        // Fill the remaining inventory slots and verify a full inventory blocks without charge loss.
        while (state.Inventory.CurrentSlots < state.Inventory.Slots.Length)
            state.Inventory.AddComponent(new ElectronEmitter((state.Inventory.CurrentSlots + 20, 0)));
        var blocked = FullContainer((4, 4), capacity: 1);
        blocked.IsLocked = true;
        state.Grid.TryPlace(blocked);

        state.Advance(0.1);

        Assert.Multiple(() =>
        {
            Assert.That(state.Grid.GetAt(4, 4), Is.SameAs(blocked));
            Assert.That(gnomes.ChargesRemaining, Is.EqualTo(29));
            Assert.That(state.PowerUps.FullContainerMoves, Is.EqualTo(1));
        });
    }

    [Test]
    public void MagicGnomes_WithEfficientHandling_LeavesConnectedEmptyReplacement()
    {
        var state = new GameStateService();
        Assert.That(state.TechTree.PurchaseNode(TechTree.EfficientHandlingId), Is.True);
        state.PowerUps.Owned.Add(new PowerUpItem { Type = PowerUpType.MagicGnomes, Tier = PowerUpTier.Small });
        Assert.That(state.TryActivatePowerUp(0, out _, out _), Is.True);

        var container = FullContainer((2, 0), capacity: 1);
        container.IsLocked = true;
        state.Grid.TryPlace(container);
        state.Grid.TryPlace(new AtomProducer((0, 0)));
        var connector = new Connector((0, 0), PortSide.Right, (2, 0), PortSide.Left,
            new[] { (1, 0) }, 0);
        state.AddConnector(connector);

        state.Advance(0.1);

        var replacement = state.Grid.GetAt(2, 0) as MatterContainer;
        Assert.Multiple(() =>
        {
            Assert.That(state.Inventory.GetComponent(0), Is.SameAs(container));
            Assert.That(replacement, Is.Not.Null);
            Assert.That(replacement, Is.Not.SameAs(container));
            Assert.That(replacement!.Count, Is.Zero);
            Assert.That(state.Connectors, Has.Count.EqualTo(1));
            Assert.That(state.PowerUps.Active.Single().ChargesRemaining, Is.EqualTo(29));
        });
    }

    [Test]
    public void FullContainerMoves_EveryHundredGrantsSmallMagicGnomes()
    {
        var state = new GameStateService { PowerUps = { FullContainerMoves = 99 } };
        var container = FullContainer((0, 0), capacity: 1);
        state.Grid.TryPlace(container);

        Assert.That(state.TryStoreContainer((0, 0), out _, out var error), Is.True, error);

        var reward = state.PowerUps.Owned.Single(item => item.Type == PowerUpType.MagicGnomes);
        Assert.Multiple(() =>
        {
            Assert.That(reward.Tier, Is.EqualTo(PowerUpTier.Small));
            Assert.That(state.PowerUps.FullContainerMoves, Is.EqualTo(100));
            Assert.That(PowerUpCatalog.Find(PowerUpType.MagicGnomes).InitialCharges(reward.Tier), Is.EqualTo(30));

            Assert.That(state.TryActivatePowerUp(0, out _, out _), Is.True);
            Assert.That(state.PowerUps.Active.Single(item => item.Type == PowerUpType.MagicGnomes)
                .ChargesRemaining, Is.EqualTo(30));
        });
    }

    [Test]
    public async Task SaleBonuses_UselessAndMarketBoomStackAdditivelyOnAllSalePaths()
    {
        var state = new GameStateService { Money = 0 };
        state.PowerUps.Owned.Add(new PowerUpItem { Type = PowerUpType.Useless, Tier = PowerUpTier.Small });
        state.PowerUps.Owned.Add(new PowerUpItem { Type = PowerUpType.MarketBoom, Tier = PowerUpTier.Small });
        Assert.That(state.TryActivatePowerUp(0, out _, out _), Is.True);
        Assert.That(state.TryActivatePowerUp(0, out _, out _), Is.True);
        Assert.That(state.SaleBonusMultiplier, Is.EqualTo(1.5).Within(0.0001));

        var atomHandler = new SellAtomHandler(state);
        var atomResponse = await atomHandler.Handle(
            new SellAtomCommand(10, 4, 4, 0, 0), CancellationToken.None);
        // Base: 10 * 8 * 2 = 160; with +50% = 240.
        Assert.That(atomResponse.MoneyEarned, Is.EqualTo(240));

        var compoundHandler = new SellCompoundHandler(state);
        var compoundResponse = await compoundHandler.Handle(
            new SellCompoundCommand(new Atom(1, 0, 0, 0, 10), new Atom(1, 0, 0, 0, 10), 2),
            CancellationToken.None);
        // Base: (10 + 10) * 2 = 40; with +50% = 60.
        Assert.That(compoundResponse.MoneyEarned, Is.EqualTo(60));

        var container = new MatterContainer((0, 0), capacity: 1);
        container.TryAdd(new Compound(new Atom(4, 0, 0, 0, 5)));
        state.Inventory.AddComponent(container);
        var containerHandler = new SellContainerHandler(state);
        var containerResponse = await containerHandler.Handle(
            new SellContainerCommand(0), CancellationToken.None);
        // Base: 5[4,0,0,0] = 5 * 4 * 1 = 20; with +50% = 30.
        Assert.That(containerResponse.MoneyEarned, Is.EqualTo(30));
        Assert.That(state.Money, Is.EqualTo(330));
    }

    [Test]
    public void SellContainer_GrantsMatchingPowerUpsAndConsumesContainer()
    {
        var state = new GameStateService();
        var container = new MatterContainer((0, 0), capacity: 2);
        container.TryAdd(new Compound(new Atom(2, 0, 0, 0, 5)));
        container.TryAdd(new Compound(new Atom(2, 0, 0, 0, 5)));
        state.Inventory.AddComponent(container);

        var sold = state.TrySellContainer(0, out var moneyEarned, out var rewards, out var error);

        Assert.Multiple(() =>
        {
            Assert.That(sold, Is.True, error);
            Assert.That(moneyEarned, Is.EqualTo(20));
            Assert.That(state.Inventory.CurrentSlots, Is.Zero);
            Assert.That(rewards.Any(item => item.Type == PowerUpType.StableProduction), Is.True);
            Assert.That(rewards.Any(item => item.Type == PowerUpType.SideOdds), Is.True);
            Assert.That(state.PowerUps.Owned, Is.EquivalentTo(rewards));
            Assert.That(rewards.All(item => item.Tier == PowerUpTier.Small), Is.True);
        });
    }

    [Test]
    public void SurveyorsCharter_DiscountsSuccessfulExploreAndFailedExploreConsumesNoCharge()
    {
        var state = new GameStateService { Money = 1000 };
        state.PowerUps.Owned.Add(new PowerUpItem { Type = PowerUpType.SurveyorsCharter, Tier = PowerUpTier.Big });
        Assert.That(state.TryActivatePowerUp(0, out _, out _), Is.True);
        var active = state.PowerUps.Active.Single();
        Assert.That(active.ChargesRemaining, Is.EqualTo(3));

        Assert.That(state.TryExploreAtlasNode((20, 0), out _, out _, out _), Is.False);
        Assert.That(active.ChargesRemaining, Is.EqualTo(3));

        state.Money = 10;
        Assert.That(state.TryExploreAtlasNode((1, 0), out var requiredCost, out _, out _), Is.False);
        Assert.That(requiredCost, Is.EqualTo(50));
        Assert.That(active.ChargesRemaining, Is.EqualTo(3));

        state.Money = 1000;
        Assert.That(state.TryExploreAtlasNode((1, 0), out var cost, out var prize, out var error), Is.True, error);
        Assert.Multiple(() =>
        {
            Assert.That(cost, Is.EqualTo(50));
            Assert.That(active.ChargesRemaining, Is.EqualTo(2));
            Assert.That(state.Money, Is.EqualTo(950 + (prize is { Type: AtlasPrizeType.Money } ? prize.Money : 0)));
        });
    }

    [Test]
    public void SurveyorsCharter_LastChargeRemovesEffectAndAllowsReactivation()
    {
        var state = new GameStateService { Money = 1000 };
        state.PowerUps.Owned.Add(new PowerUpItem { Type = PowerUpType.SurveyorsCharter, Tier = PowerUpTier.Small });
        Assert.That(state.TryActivatePowerUp(0, out _, out _), Is.True);
        Assert.That(state.TryExploreAtlasNode((1, 0), out _, out _, out _), Is.True);
        Assert.That(state.PowerUps.Active, Is.Empty);

        state.PowerUps.Owned.Add(new PowerUpItem { Type = PowerUpType.SurveyorsCharter, Tier = PowerUpTier.Small });
        Assert.That(state.TryActivatePowerUp(0, out _, out _), Is.True);
    }

    [Test]
    public void ElementalVision_AllowsHighNucleusAndExpiryKeepsConfiguredNucleusProduction()
    {
        var state = new GameStateService();
        var stabilizer = new CoreStabilizer((0, 0));
        state.Grid.TryPlace(stabilizer);

        Assert.That(state.TryConfigureCoreStabilizer((0, 0), 5, out _), Is.False);
        state.PowerUps.Owned.Add(new PowerUpItem { Type = PowerUpType.ElementalVision, Tier = PowerUpTier.Small });
        Assert.That(state.TryActivatePowerUp(0, out _, out _), Is.True);
        Assert.That(state.MaximumSelectableNucleus, Is.EqualTo(99));
        Assert.That(state.TryConfigureCoreStabilizer((0, 0), 88, out var error), Is.True, error);
        Assert.That(stabilizer.ElementType, Is.EqualTo(88));

        state.Advance(121);

        Assert.That(state.IsElementalVisionActive, Is.False);
        Assert.That(state.TryConfigureCoreStabilizer((0, 0), 77, out _), Is.False);
        Assert.That(stabilizer.ElementType, Is.EqualTo(88));
        stabilizer.Produce(1.0, new[] { stabilizer.OutputSide });
        Assert.That(stabilizer.TryTakeNucleus(stabilizer.OutputSide, out var nucleus), Is.True);
        Assert.That(nucleus, Is.EqualTo(88));
    }

    [Test]
    public void StableProduction_ThroughGameLoop_OutputsExactBlueprintAtom()
    {
        var state = new GameStateService(includeStarterNetwork: true);
        var blueprint = new Atom(3, 0, 4, 1, 27);
        state.PowerUps.Owned.Add(new PowerUpItem
        {
            Type = PowerUpType.StableProduction,
            Tier = PowerUpTier.Small,
            Payload = PowerUpPayloads.EncodeStableBlueprint(blueprint)
        });
        Assert.That(state.TryActivatePowerUp(0, out _, out _), Is.True);
        Assert.That(state.TrySelectPowerUpTarget(0, 0, out var error), Is.True, error);

        state.Advance(2.1);

        var container = state.Grid.GetAt(1, 0) as MatterContainer;
        Assert.That(container, Is.Not.Null);
        Assert.That(container!.Count, Is.EqualTo(1));
        var atom = container.Items[0].Atoms[0].Atom;
        Assert.That((atom.NucleusNumber, atom.Top, atom.Right, atom.Bottom, atom.Left),
            Is.EqualTo((27, 3, 0, 4, 1)));
    }

    [Test]
    public void PowerUpPersistence_RoundTripsOwnedActiveTargetsAndCounter()
    {
        var state = new GameStateService();
        state.Grid.TryPlace(new AtomProducer((2, 2)));
        state.PowerUps.Owned.Add(new PowerUpItem
        {
            Type = PowerUpType.SideOdds,
            Tier = PowerUpTier.Big,
            Payload = PowerUpPayloads.EncodeSideOdds(3, 2)
        });
        state.PowerUps.Owned.Add(new PowerUpItem
        {
            Type = PowerUpType.StableProduction,
            Tier = PowerUpTier.Small,
            Payload = PowerUpPayloads.EncodeStableBlueprint(new Atom(1, 1, 0, 0, 9))
        });
        Assert.That(state.TryActivatePowerUp(1, out _, out _), Is.True);
        Assert.That(state.TrySelectPowerUpTarget(2, 2, out _), Is.True);
        state.PowerUps.Owned.Add(new PowerUpItem { Type = PowerUpType.MagicGnomes, Tier = PowerUpTier.Big });
        Assert.That(state.TryActivatePowerUp(1, out _, out _), Is.True);
        state.PowerUps.FullContainerMoves = 57;
        state.Advance(15);

        var json = GameSaveSerializer.Serialize(state.CaptureSave());
        var loaded = GameSaveSerializer.Deserialize(json);
        var restored = new GameStateService();
        var result = restored.TryRestoreSave(loaded);

        Assert.That(result, Is.True);
        Assert.Multiple(() =>
        {
            Assert.That(restored.PowerUps.FullContainerMoves, Is.EqualTo(57));
            Assert.That(restored.PowerUps.Owned, Has.Count.EqualTo(1));
            Assert.That(restored.PowerUps.Owned[0].Type, Is.EqualTo(PowerUpType.SideOdds));
            Assert.That(restored.PowerUps.Owned[0].Tier, Is.EqualTo(PowerUpTier.Big));
            Assert.That(restored.PowerUps.Owned[0].Payload, Is.EqualTo(PowerUpPayloads.EncodeSideOdds(3, 2)));

            var stable = restored.PowerUps.Active.Single(effect => effect.Type == PowerUpType.StableProduction);
            Assert.That(stable.Target, Is.EqualTo(PowerUpTarget.OnGrid(2, 2)));
            Assert.That(stable.RemainingSeconds, Is.EqualTo(105).Within(0.01));
            var gnomes = restored.PowerUps.Active.Single(effect => effect.Type == PowerUpType.MagicGnomes);
            Assert.That(gnomes.Tier, Is.EqualTo(PowerUpTier.Big));
            Assert.That(gnomes.ChargesRemaining, Is.EqualTo(40));
        });
    }

    [Test]
    public void PowerUpPersistence_OldSaveStartsWithNoPowerUpsAndZeroCounter()
    {
        var state = new GameStateService();
        state.PowerUps.Owned.Add(new PowerUpItem { Type = PowerUpType.Useless, Tier = PowerUpTier.Small });
        state.PowerUps.FullContainerMoves = 25;

        var loaded = GameSaveSerializer.Deserialize("{\"version\":1}");
        Assert.That(state.TryRestoreSave(loaded), Is.True);
        Assert.That(state.PowerUps.Owned, Is.Empty);
        Assert.That(state.PowerUps.Active, Is.Empty);
        Assert.That(state.PowerUps.FullContainerMoves, Is.Zero);
    }

    private static MatterContainer FullContainer((int X, int Y) position, int capacity)
    {
        var container = new MatterContainer(position, capacity: capacity);
        for (var index = 0; index < capacity; index++)
            container.TryAdd(new Compound(new Atom(1, 0, 0, 0, 5)));
        return container;
    }
}
