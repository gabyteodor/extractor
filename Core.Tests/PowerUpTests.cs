// File: PowerUpTests.cs
// Purpose: Unit tests for power-up catalog, payloads, recipes, effects and persistence.
// Part of: Elemental Synthesis - Game Specification

using System;
using System.Collections.Generic;
using System.Linq;
using ElementalSynthesis.Core;
using NUnit.Framework;

namespace ElementalSynthesis.Core.Tests;

[TestFixture]
public class PowerUpTests
{
    [Test]
    public void Catalog_HasThirteenUniquePowerUpsWithExpectedTargetsAndTiers()
    {
        Assert.That(PowerUpCatalog.All, Has.Count.EqualTo(13));
        Assert.That(PowerUpCatalog.All.Select(definition => definition.Id).Distinct().Count(), Is.EqualTo(13));

        Assert.That(PowerUpCatalog.Find(PowerUpType.StableProduction).TargetComponentTypeId, Is.EqualTo("AP"));
        Assert.That(PowerUpCatalog.Find(PowerUpType.SideOdds).TargetComponentTypeId, Is.EqualTo("AP"));
        Assert.That(PowerUpCatalog.Find(PowerUpType.Overcharge).TargetComponentTypeId, Is.EqualTo("AP"));
        Assert.That(PowerUpCatalog.Find(PowerUpType.FullCircle).TargetComponentTypeId, Is.EqualTo("LE"));
        Assert.That(PowerUpCatalog.Find(PowerUpType.WeAreRich).TargetComponentTypeId, Is.EqualTo("CE"));
        Assert.That(PowerUpCatalog.Find(PowerUpType.StabilizerField).TargetComponentTypeId, Is.EqualTo("CE"));

        Assert.That(PowerUpCatalog.Find(PowerUpType.PatternInsight).IsTargeted, Is.False);
        Assert.That(PowerUpCatalog.Find(PowerUpType.PatternInsight).IsChargeBased, Is.False);
        Assert.That(PowerUpCatalog.Find(PowerUpType.PatternInsight).DurationSeconds(PowerUpTier.Small),
            Is.EqualTo(120));
        Assert.That(PowerUpCatalog.Find(PowerUpType.PatternInsight).DurationSeconds(PowerUpTier.Big),
            Is.EqualTo(240));

        Assert.That(PowerUpCatalog.Find(PowerUpType.StableProduction).DurationSeconds(PowerUpTier.Small), Is.EqualTo(120));
        Assert.That(PowerUpCatalog.Find(PowerUpType.StableProduction).DurationSeconds(PowerUpTier.Big), Is.EqualTo(240));
        Assert.That(PowerUpCatalog.Find(PowerUpType.MagicGnomes).InitialCharges(PowerUpTier.Small), Is.EqualTo(30));
        Assert.That(PowerUpCatalog.Find(PowerUpType.MagicGnomes).InitialCharges(PowerUpTier.Big), Is.EqualTo(40));
        Assert.That(PowerUpCatalog.Find(PowerUpType.SurveyorsCharter).InitialCharges(PowerUpTier.Small), Is.EqualTo(1));
        Assert.That(PowerUpCatalog.Find(PowerUpType.SurveyorsCharter).InitialCharges(PowerUpTier.Big), Is.EqualTo(3));
    }

    [Test]
    public void PatternInsight_EffectSnapshot_IsActiveForFiveSecondScans()
    {
        var state = new PowerUpState();
        state.AddActive(new PowerUpItem { Type = PowerUpType.PatternInsight, Tier = PowerUpTier.Small }, null);

        var effects = state.CaptureEffects();

        Assert.That(effects.PatternInsightActive, Is.True);
    }

    [Test]
    public void Factory_StableProduction_RollsValidBlueprintAndRoundTripsDetail()
    {
        for (var seed = 0; seed < 50; seed++)
        {
            var item = PowerUpFactory.Create(PowerUpType.StableProduction, PowerUpTier.Small, new Random(seed));
            Assert.That(PowerUpPayloads.TryParseStableBlueprint(item.Payload, out var blueprint), Is.True);
            Assert.Multiple(() =>
            {
                Assert.That(blueprint.NucleusNumber, Is.InRange(1, 99));
                Assert.That(blueprint.Top, Is.InRange(0, 4));
                Assert.That(blueprint.Right, Is.InRange(0, 4));
                Assert.That(blueprint.Bottom, Is.InRange(0, 4));
                Assert.That(blueprint.Left, Is.InRange(0, 4));
                Assert.That(blueprint.TotalElectrons, Is.GreaterThanOrEqualTo(1));
            });

            var detail = PowerUpPayloads.EncodeDetail(item);
            Assert.That(PowerUpPayloads.TryDecodeDetail(detail, out var decoded), Is.True);
            Assert.That(decoded.Type, Is.EqualTo(PowerUpType.StableProduction));
            Assert.That(decoded.Tier, Is.EqualTo(PowerUpTier.Small));
            Assert.That(decoded.Payload, Is.EqualTo(item.Payload));
        }
    }

    [Test]
    public void Factory_SideOdds_RollsValidSideAndElectrons()
    {
        for (var seed = 0; seed < 50; seed++)
        {
            var item = PowerUpFactory.Create(PowerUpType.SideOdds, PowerUpTier.Big, new Random(seed));
            Assert.That(PowerUpPayloads.TryParseSideOdds(item.Payload, out var payload), Is.True);
            Assert.That(payload.Side, Is.InRange(0, 3));
            Assert.That(payload.Electrons, Is.InRange(1, 4));
        }
    }

    [Test]
    public void AtlasPrize_PowerUpDetail_DescribesConcreteTierAndPayload()
    {
        var item = new PowerUpItem
        {
            Type = PowerUpType.StableProduction,
            Tier = PowerUpTier.Big,
            Payload = PowerUpPayloads.EncodeStableBlueprint(new Atom(1, 0, 2, 3, 17))
        };
        var prize = new AtlasPrize
        {
            Type = AtlasPrizeType.PowerUp,
            Detail = PowerUpPayloads.EncodeDetail(item)
        };

        Assert.That(prize.Describe(), Does.Contain("Power-up"));
        Assert.That(prize.Describe(), Does.Contain("Stable Production"));
        Assert.That(prize.Describe(), Does.Contain("Big"));
        Assert.That(prize.Describe(), Does.Contain("17[1,0,2,3]"));
        Assert.That(prize.Detail, Does.Contain("Stable Production"));
    }

    [Test]
    public void Recipes_FullContainerOfIdenticalAtoms_GrantsStableProductionAndSideOdds()
    {
        var container = new MatterContainer((0, 0), capacity: 2);
        container.TryAdd(new Compound(new Atom(2, 0, 0, 0, 5)));
        container.TryAdd(new Compound(new Atom(2, 0, 0, 0, 5)));

        var rewards = PowerUpRecipes.Evaluate(container, new Random(1));

        Assert.That(rewards.Any(item => item.Type == PowerUpType.StableProduction), Is.True);
        Assert.That(rewards.Count(item => item.Type == PowerUpType.SideOdds), Is.EqualTo(1));
        var stable = rewards.First(item => item.Type == PowerUpType.StableProduction);
        Assert.That(PowerUpPayloads.TryParseStableBlueprint(stable.Payload, out _), Is.True);
    }

    [Test]
    public void Recipes_SideOdds_OneRewardPerMatchingSharedNonZeroSide()
    {
        var container = new MatterContainer((0, 0), capacity: 2);
        container.TryAdd(new Compound(new Atom(1, 2, 3, 0, 5)));
        container.TryAdd(new Compound(new Atom(1, 2, 3, 0, 6)));

        var rewards = PowerUpRecipes.Evaluate(container, new Random(2));

        Assert.That(rewards.Count(item => item.Type == PowerUpType.SideOdds), Is.EqualTo(3));
    }

    [Test]
    public void Recipes_InertFullContainer_GrantsUseless()
    {
        var container = new MatterContainer((0, 0), capacity: 2);
        container.TryAdd(new Compound(new Atom(0, 0, 0, 0, 5)));
        container.TryAdd(new Compound(new Atom(0, 0, 0, 0, 5)));

        var rewards = PowerUpRecipes.Evaluate(container, new Random(3));

        Assert.That(rewards.Any(item => item.Type == PowerUpType.Useless), Is.True);
        Assert.That(rewards.Any(item => item.Type == PowerUpType.WeAreRich), Is.False);
    }

    [Test]
    public void Recipes_NonInertFullContainer_GrantsWeAreRich()
    {
        var container = new MatterContainer((0, 0), capacity: 2);
        container.TryAdd(TwoAtomCompound(nucleus: 5));
        container.TryAdd(TwoAtomCompound(nucleus: 6));

        var rewards = PowerUpRecipes.Evaluate(container, new Random(4));

        Assert.That(rewards.Any(item => item.Type == PowerUpType.WeAreRich), Is.True);
    }

    [Test]
    public void Recipes_OddAtomCompoundsDistinctForty_GrantsOverchargeAndOverclock()
    {
        var container = new MatterContainer((0, 0), capacity: 40);
        for (var nucleus = 1; nucleus <= 40; nucleus++)
        {
            var compound = new Compound("*");
            compound.Atoms.Add(new PositionedAtom(new Atom(0, 0, 0, 0, nucleus), 0, 0));
            compound.Atoms.Add(new PositionedAtom(new Atom(0, 0, 0, 0, nucleus), 1, 0));
            compound.Atoms.Add(new PositionedAtom(new Atom(0, 0, 0, 0, nucleus + 100), 2, 0));
            container.TryAdd(compound);
        }

        var rewards = PowerUpRecipes.Evaluate(container, new Random(5));

        Assert.That(rewards.Any(item => item.Type == PowerUpType.Overcharge), Is.True);
        Assert.That(rewards.Any(item => item.Type == PowerUpType.Overclock), Is.True);
    }

    [Test]
    public void Recipes_CyclicCompoundInAnyFill_GrantsFullCircle()
    {
        var container = new MatterContainer((0, 0), capacity: 5);
        container.TryAdd(CyclicSquareCompound());

        var rewards = PowerUpRecipes.Evaluate(container, new Random(6));

        Assert.That(rewards.Any(item => item.Type == PowerUpType.FullCircle), Is.True);
    }

    [Test]
    public void Recipes_ZeroSideCompoundsCountTwentyFive_GrantsStabilizerField()
    {
        var container = new MatterContainer((0, 0), capacity: 25);
        for (var index = 0; index < 25; index++)
            container.TryAdd(TwoAtomCompound(nucleus: index + 1));

        var rewards = PowerUpRecipes.Evaluate(container, new Random(7));

        Assert.That(rewards.Any(item => item.Type == PowerUpType.StabilizerField), Is.True);
    }

    [Test]
    public void Recipes_StrengthFourBondCompounds_GrantsMarketBoom()
    {
        var container = new MatterContainer((0, 0), capacity: 2);
        container.TryAdd(BondedTwoAtomCompound(strength: 4, nucleus: 5));
        container.TryAdd(BondedTwoAtomCompound(strength: 4, nucleus: 6));

        var rewards = PowerUpRecipes.Evaluate(container, new Random(8));

        Assert.That(rewards.Any(item => item.Type == PowerUpType.MarketBoom), Is.True);
    }

    [Test]
    public void Recipes_FullContainerHighNucleiSingleAtoms_GrantsSurveyorsCharter()
    {
        var container = new MatterContainer((0, 0), capacity: 5);
        for (var nucleus = 25; nucleus < 30; nucleus++)
            container.TryAdd(new Compound(new Atom(1, 0, 0, 0, nucleus)));

        var rewards = PowerUpRecipes.Evaluate(container, new Random(9));

        Assert.That(rewards.Any(item => item.Type == PowerUpType.SurveyorsCharter), Is.True);
    }

    [Test]
    public void Recipes_HighNucleusElectronSingleAtoms_GrantsElementalVision()
    {
        var container = new MatterContainer((0, 0), capacity: 2);
        container.TryAdd(new Compound(new Atom(1, 0, 0, 0, 40)));
        container.TryAdd(new Compound(new Atom(1, 0, 0, 0, 41)));

        var rewards = PowerUpRecipes.Evaluate(container, new Random(10));

        Assert.That(rewards.Any(item => item.Type == PowerUpType.ElementalVision), Is.True);
    }

    [Test]
    public void PowerUpState_AdvanceTimers_PausesInventoryTargetAndExpiresTimedEffects()
    {
        var state = new PowerUpState();
        var global = state.AddActive(new PowerUpItem { Type = PowerUpType.Useless, Tier = PowerUpTier.Small }, null);
        var targeted = state.AddActive(
            new PowerUpItem { Type = PowerUpType.Overcharge, Tier = PowerUpTier.Small },
            PowerUpTarget.InInventory(2));
        var charge = state.AddActive(
            new PowerUpItem { Type = PowerUpType.MagicGnomes, Tier = PowerUpTier.Small }, null);
        charge.ChargesRemaining = 1;

        state.AdvanceTimers(30);

        Assert.That(global.RemainingSeconds, Is.EqualTo(90).Within(0.001));
        Assert.That(targeted.RemainingSeconds, Is.EqualTo(120).Within(0.001));
        Assert.That(charge.ChargesRemaining, Is.EqualTo(1));

        state.AdvanceTimers(90);
        Assert.That(state.Active.Any(effect => effect.Type == PowerUpType.Useless), Is.False);
        Assert.That(state.Active.Any(effect => effect.Type == PowerUpType.Overcharge), Is.True);
    }

    [Test]
    public void PowerUpState_SaveRoundTrip_PreservesOwnedActiveTargetsAndCounter()
    {
        var state = new PowerUpState
        {
            FullContainerMoves = 142
        };
        state.Owned.Add(new PowerUpItem
        {
            Type = PowerUpType.SideOdds,
            Tier = PowerUpTier.Big,
            Payload = PowerUpPayloads.EncodeSideOdds(2, 4)
        });
        state.AddActive(
            new PowerUpItem { Type = PowerUpType.Useless, Tier = PowerUpTier.Small }, null).RemainingSeconds = 77.5;
        state.AddActive(
            new PowerUpItem { Type = PowerUpType.WeAreRich, Tier = PowerUpTier.Big },
            PowerUpTarget.OnGrid(3, -2)).RemainingSeconds = 222;
        state.AddActive(
            new PowerUpItem { Type = PowerUpType.MagicGnomes, Tier = PowerUpTier.Big }, null).ChargesRemaining = 17;

        var data = new GameSaveData { PowerUps = state.CaptureData() };
        var json = GameSaveSerializer.Serialize(data);
        var loaded = GameSaveSerializer.Deserialize(json)!;
        var restored = new PowerUpState();
        restored.Restore(loaded.PowerUps, (type, target) =>
            target.Kind == PowerUpTargetKind.Grid && target.X == 3 && target.Y == -2);

        Assert.Multiple(() =>
        {
            Assert.That(restored.FullContainerMoves, Is.EqualTo(142));
            Assert.That(restored.Owned, Has.Count.EqualTo(1));
            Assert.That(restored.Owned[0].Type, Is.EqualTo(PowerUpType.SideOdds));
            Assert.That(restored.Owned[0].Tier, Is.EqualTo(PowerUpTier.Big));
            Assert.That(restored.Owned[0].Payload, Is.EqualTo(PowerUpPayloads.EncodeSideOdds(2, 4)));
            Assert.That(restored.Active, Has.Count.EqualTo(3));
            Assert.That(restored.Active.Single(effect => effect.Type == PowerUpType.Useless).RemainingSeconds,
                Is.EqualTo(77.5));
            Assert.That(restored.Active.Single(effect => effect.Type == PowerUpType.WeAreRich).Target,
                Is.EqualTo(PowerUpTarget.OnGrid(3, -2)));
            Assert.That(restored.Active.Single(effect => effect.Type == PowerUpType.MagicGnomes).ChargesRemaining,
                Is.EqualTo(17));
        });
    }

    [Test]
    public void PowerUpState_Restore_OldSaveWithoutPowerUpsStartsEmpty()
    {
        var loaded = GameSaveSerializer.Deserialize("{\"version\":1}")!;
        var state = new PowerUpState { FullContainerMoves = 99 };
        state.Owned.Add(new PowerUpItem { Type = PowerUpType.Useless, Tier = PowerUpTier.Small });

        state.Restore(loaded.PowerUps);

        Assert.That(state.Owned, Is.Empty);
        Assert.That(state.Active, Is.Empty);
        Assert.That(state.FullContainerMoves, Is.Zero);
    }

    [Test]
    public void AtomProducer_StableProduction_OutputsExactBlueprintAndConsumesNucleus()
    {
        var producer = new AtomProducer((4, 5));
        producer.SetMaximumElectronsPerAtom(1);
        producer.TryAddNucleus(99);
        var blueprint = new Atom(0, 4, 2, 0, 37);
        var effects = Effects(new PowerUpItem
        {
            Type = PowerUpType.StableProduction,
            Tier = PowerUpTier.Small,
            Payload = PowerUpPayloads.EncodeStableBlueprint(blueprint)
        }, PowerUpTarget.OnGrid(4, 5));

        var produced = producer.Produce(1.0, effects);

        Assert.That(produced, Is.EqualTo(1));
        Assert.That(producer.NucleusBuffer, Is.Zero);
        var atom = producer.TakeOutput()!.Atoms[0].Atom;
        Assert.That((atom.NucleusNumber, atom.Top, atom.Right, atom.Bottom, atom.Left),
            Is.EqualTo((37, 0, 4, 2, 0)));
    }

    [Test]
    public void AtomProducer_SideOdds_GuaranteesPayloadSideOutsideCap()
    {
        var producer = new AtomProducer((0, 0));
        producer.SetMaximumElectronsPerAtom(1);
        producer.TryAddNucleus(5);
        var effects = Effects(new PowerUpItem
        {
            Type = PowerUpType.SideOdds,
            Tier = PowerUpTier.Small,
            Payload = PowerUpPayloads.EncodeSideOdds(1, 4)
        }, PowerUpTarget.OnGrid(0, 0));

        producer.Produce(1.0, effects);

        var atom = producer.TakeOutput()!.Atoms[0].Atom;
        Assert.That(atom.Right, Is.EqualTo(4));
        Assert.That(atom.Top + atom.Bottom + atom.Left, Is.LessThanOrEqualTo(1));
    }

    [Test]
    public void LinkEnhancer_EnhanceAll_CreatesEveryPossibleLink()
    {
        var compound = CompoundOf(
            (new Atom(0, 1, 0, 0, 5), 0, 0),
            (new Atom(0, 1, 0, 1, 5), 1, 0),
            (new Atom(0, 0, 0, 1, 5), 2, 0));

        var result = LinkEnhancer.EnhanceAll(compound);

        Assert.That(result.Bonds.Count, Is.EqualTo(2));
        Assert.That(compound.Bonds, Is.Empty);
    }

    [Test]
    public void LinkEnhancer_Update_WithFullCircleEffect_CreatesAllLinks()
    {
        var enhancer = new LinkEnhancer((0, 0));
        enhancer.EnqueueInput(CompoundOf(
            (new Atom(0, 1, 0, 0, 5), 0, 0),
            (new Atom(0, 1, 0, 1, 5), 1, 0),
            (new Atom(0, 0, 0, 1, 5), 2, 0)));
        var effects = Effects(
            new PowerUpItem { Type = PowerUpType.FullCircle, Tier = PowerUpTier.Small },
            PowerUpTarget.OnGrid(0, 0));

        enhancer.Update(LinkEnhancer.BaseProcessingTimeSeconds, effects);

        Assert.That(enhancer.TryTakeOutput(out var output), Is.True);
        Assert.That(output!.Bonds.Count, Is.EqualTo(2));
    }

    [Test]
    public void CompoundEnricher_WeAreRich_GuaranteesSuccessAndFillsEveryZeroSide()
    {
        var enricher = new CompoundEnricher((0, 0)) { TimeReductionLevel = CompoundEnricher.MaximumTimeReductionLevel };
        var compound = CompoundOf((new Atom(0, 0, 1, 0, 5), 0, 0));
        enricher.EnqueueInput(compound);
        var effects = Effects(
            new PowerUpItem { Type = PowerUpType.WeAreRich, Tier = PowerUpTier.Small },
            PowerUpTarget.OnGrid(0, 0));

        enricher.Update(1.0, effects);

        Assert.That(enricher.TryTakeOutput(out var output), Is.True);
        Assert.That(output!.Atoms[0].Atom.Top, Is.InRange(1, 4));
        Assert.That(output.Atoms[0].Atom.Right, Is.InRange(1, 4));
        Assert.That(output.Atoms[0].Atom.Bottom, Is.EqualTo(1));
        Assert.That(output.Atoms[0].Atom.Left, Is.InRange(1, 4));
    }

    [Test]
    public void CompoundEnricher_StabilizerField_NeverDestroysCompounds()
    {
        var enricher = new CompoundEnricher((0, 0)) { TimeReductionLevel = CompoundEnricher.MaximumTimeReductionLevel };
        for (var index = 0; index < 40; index++)
            enricher.EnqueueInput(CompoundOf((new Atom(0, 0, 0, 0, 5), 0, 0)));
        var effects = Effects(
            new PowerUpItem { Type = PowerUpType.StabilizerField, Tier = PowerUpTier.Small },
            PowerUpTarget.OnGrid(0, 0));

        enricher.Update(40.0, effects);

        Assert.That(enricher.OutputCount, Is.EqualTo(40));
        Assert.That(enricher.LastBroken, Is.Null);
    }

    [Test]
    public void Filters_Overclock_ProcessesInOneSecondOnlyWhenStartedWhileActive()
    {
        var electronFilter = new ElectronFilterComponent((0, 0));
        electronFilter.EnqueueInput(new Compound(new Atom(1, 0, 0, 0, 5)));
        electronFilter.Update(0.5, overclock: true);
        Assert.That(electronFilter.SuccessCount + electronFilter.FailCount, Is.Zero);
        electronFilter.Update(0.5, overclock: false);
        Assert.That(electronFilter.SuccessCount + electronFilter.FailCount, Is.EqualTo(1),
            "Expiry mid-operation must not interrupt an operation that started under Overclock.");

        var nucleusFilter = new NucleusFilterComponent((0, 0));
        nucleusFilter.EnqueueInput(new Compound(new Atom(1, 0, 0, 0, 5)));
        nucleusFilter.Update(0.5, overclock: false);
        nucleusFilter.Update(0.5, overclock: true);
        Assert.That(nucleusFilter.SuccessCount + nucleusFilter.FailCount, Is.Zero,
            "Activation mid-operation must not speed up the operation already in progress.");
        nucleusFilter.Update(9.0, overclock: false);
        Assert.That(nucleusFilter.SuccessCount + nucleusFilter.FailCount, Is.EqualTo(1));

        var compoundFilter = new CompoundInertFilter((0, 0));
        compoundFilter.EnqueueInput(CompoundOf((new Atom(0, 0, 0, 0, 5), 0, 0)));
        compoundFilter.Update(1.0, overclock: true);
        Assert.That(compoundFilter.SuccessCount, Is.EqualTo(1));
    }

    [Test]
    public void PowerUpState_RecordFullContainerMove_GrantsGnomesEveryHundredMoves()
    {
        var state = new PowerUpState { FullContainerMoves = 99 };
        var granted = state.RecordFullContainerMove(new Random(1));

        Assert.That(granted, Is.Not.Null);
        Assert.That(granted!.Type, Is.EqualTo(PowerUpType.MagicGnomes));
        Assert.That(granted.Tier, Is.EqualTo(PowerUpTier.Small));
        Assert.That(state.Owned, Has.Count.EqualTo(1));
        Assert.That(state.FullContainerMoveProgress, Is.Zero);

        Assert.That(state.RecordFullContainerMove(new Random(2)), Is.Null);
        Assert.That(state.FullContainerMoveProgress, Is.EqualTo(1));
    }

    private static PowerUpEffects Effects(PowerUpItem item, PowerUpTarget target)
    {
        var state = new PowerUpState();
        state.AddActive(item, target);
        return state.CaptureEffects();
    }

    private static Compound TwoAtomCompound(int nucleus)
    {
        var compound = new Compound("*-*");
        compound.Atoms.Add(new PositionedAtom(new Atom(1, 0, 0, 0, nucleus), 0, 0));
        compound.Atoms.Add(new PositionedAtom(new Atom(0, 0, 0, 0, nucleus + 1), 1, 0));
        return compound;
    }

    private static Compound BondedTwoAtomCompound(int strength, int nucleus)
    {
        var compound = new Compound("*-*");
        compound.Atoms.Add(new PositionedAtom(new Atom(0, 0, 0, 0, nucleus), 0, 0));
        compound.Atoms.Add(new PositionedAtom(new Atom(0, 0, 0, 0, nucleus + 1), 1, 0));
        compound.Bonds.Add(new CompoundBond((0, 0), (1, 0), strength));
        return compound;
    }

    private static Compound CyclicSquareCompound()
    {
        var compound = new Compound("*-*");
        compound.Atoms.Add(new PositionedAtom(new Atom(0, 0, 0, 0, 5), 0, 0));
        compound.Atoms.Add(new PositionedAtom(new Atom(0, 0, 0, 0, 6), 1, 0));
        compound.Atoms.Add(new PositionedAtom(new Atom(0, 0, 0, 0, 7), 1, 1));
        compound.Atoms.Add(new PositionedAtom(new Atom(0, 0, 0, 0, 8), 0, 1));
        compound.Bonds.Add(new CompoundBond((0, 0), (1, 0), 1));
        compound.Bonds.Add(new CompoundBond((1, 0), (1, 1), 1));
        compound.Bonds.Add(new CompoundBond((1, 1), (0, 1), 1));
        compound.Bonds.Add(new CompoundBond((0, 1), (0, 0), 1));
        return compound;
    }

    private static Compound CompoundOf(params (Atom Atom, int X, int Y)[] atoms)
    {
        var compound = new Compound("*");
        foreach (var (atom, x, y) in atoms)
            compound.Atoms.Add(new PositionedAtom(atom, x, y));
        return compound;
    }
}
