// File: QuestTests.cs
// Purpose: Unit/integration tests for quest acquisition, activation, completion and persistence.
// Part of: Elemental Synthesis - Game Specification

using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using ElementalSynthesis.Application.Handlers;
using ElementalSynthesis.Application.Services;
using ElementalSynthesis.Core;
using NUnit.Framework;

namespace ElementalSynthesis.Application.Tests;

[TestFixture]
public class QuestTests
{
    [Test]
    public void TryExploreAtlasNode_QuestPrize_AddsStoredQuest()
    {
        var state = new GameStateService { Money = 1000 };
        var quest = QuestFactory.CreateAtomQuest(new Random(4));
        state.Atlas.GetNode(1, 0)!.Prize = new AtlasPrize
        {
            Type = AtlasPrizeType.Quest,
            Detail = QuestFactory.EncodeDetail(quest)
        };

        var explored = state.TryExploreAtlasNode((1, 0), out _, out var prize, out var error);

        Assert.That(explored, Is.True, error);
        var stored = state.Quests.StoredQuests.Single();
        Assert.Multiple(() =>
        {
            Assert.That(state.Quests.ActiveCount, Is.Zero);
            Assert.That(stored.Type, Is.EqualTo(QuestType.AtomExactNucleus));
            Assert.That(stored.Number, Is.EqualTo(quest.Number));
            Assert.That(state.Money, Is.EqualTo(900));
            Assert.That(prize!.Type, Is.EqualTo(AtlasPrizeType.Quest));
            Assert.That(prize.Describe(), Does.StartWith("Quest:"));
        });
    }

    [Test]
    public async Task ActivateQuestHandler_StoredQuest_MovesToActiveUpToLimit()
    {
        var state = new GameStateService();
        var quests = Enumerable.Range(0, 4)
            .Select(index => new Quest(
                Guid.NewGuid(), QuestType.AtomExactNucleus, 20 + index, null, Quest.RewardBaseMoney))
            .ToList();
        foreach (var quest in quests) state.Quests.Add(quest);
        var handler = new ActivateQuestHandler(state);

        for (var index = 0; index < 3; index++)
        {
            var response = await handler.Handle(new ActivateQuestCommand(quests[index].Id), CancellationToken.None);
            Assert.That(response.Success, Is.True, response.Error);
        }

        var fourth = await handler.Handle(new ActivateQuestCommand(quests[3].Id), CancellationToken.None);

        Assert.Multiple(() =>
        {
            Assert.That(fourth.Success, Is.False);
            Assert.That(fourth.Error, Does.Contain("3"));
            Assert.That(state.ActiveQuestCount, Is.EqualTo(3));
            Assert.That(state.GetStoredQuests().Count, Is.EqualTo(1));
        });
    }

    [Test]
    public async Task AbandonQuestHandler_StoredAndActiveQuests_RemovedWithoutReward()
    {
        var state = new GameStateService { Money = 500 };
        var stored = QuestFactory.CreateAtomQuest(new Random(1));
        var active = QuestFactory.CreateCompoundQuest(new Random(2));
        state.Quests.Add(stored);
        state.Quests.Add(active);
        Assert.That(state.TryActivateQuest(active.Id, out var activateError), Is.True, activateError);
        var handler = new AbandonQuestHandler(state);

        var storedResponse = await handler.Handle(new AbandonQuestCommand(stored.Id), CancellationToken.None);
        var activeResponse = await handler.Handle(new AbandonQuestCommand(active.Id), CancellationToken.None);

        Assert.Multiple(() =>
        {
            Assert.That(storedResponse.Success, Is.True, storedResponse.Error);
            Assert.That(activeResponse.Success, Is.True, activeResponse.Error);
            Assert.That(state.Quests.Quests, Is.Empty);
            Assert.That(state.Money, Is.EqualTo(500));
        });
    }

    [Test]
    public void Advance_NewMatchingAtom_CompletesActiveQuestWithProducedAtomValue()
    {
        var state = new GameStateService { Money = 0 };
        var quest = new Quest(
            Guid.NewGuid(), QuestType.AtomExactNucleus, 37, null, Quest.RewardBaseMoney);
        state.Quests.Add(quest);
        Assert.That(state.TryActivateQuest(quest.Id, out var error), Is.True, error);

        var producer = new AtomProducer((0, 0));
        producer.TryAddNucleus(37);
        state.Grid.TryPlace(producer);
        AddEmitterToProducer(state, producer);

        state.Advance(1.05);

        var producedAtom = producer.LastProcessed!.Atoms.Single().Atom;
        var expectedReward = Quest.RewardBaseMoney + 10 * AtomMoneyCalculator.CalculateMoney(producedAtom);
        Assert.Multiple(() =>
        {
            Assert.That(state.Quests.Quests, Is.Empty);
            Assert.That(state.Money, Is.EqualTo(expectedReward));
        });
    }

    [Test]
    public void Advance_InactiveQuest_DoesNotComplete()
    {
        var state = new GameStateService { Money = 0 };
        var quest = new Quest(
            Guid.NewGuid(), QuestType.AtomExactNucleus, 37, null, Quest.RewardBaseMoney);
        state.Quests.Add(quest);
        var producer = new AtomProducer((0, 0));
        producer.TryAddNucleus(37);
        state.Grid.TryPlace(producer);
        AddEmitterToProducer(state, producer);

        state.Advance(1.05);

        Assert.Multiple(() =>
        {
            Assert.That(state.Quests.StoredCount, Is.EqualTo(1));
            Assert.That(state.Quests.Find(quest.Id)!.IsActive, Is.False);
            Assert.That(state.Money, Is.Zero);
        });
    }

    [Test]
    public void Advance_SameProducedItem_CompletesAllMatchingActiveQuests()
    {
        var state = new GameStateService { Money = 0 };
        var first = new Quest(Guid.NewGuid(), QuestType.AtomExactNucleus, 22, null, Quest.RewardBaseMoney);
        var second = new Quest(Guid.NewGuid(), QuestType.AtomExactNucleus, 22, null, Quest.RewardBaseMoney);
        state.Quests.Add(first);
        state.Quests.Add(second);
        state.TryActivateQuest(first.Id, out _);
        state.TryActivateQuest(second.Id, out _);
        var producer = new AtomProducer((0, 0));
        producer.TryAddNucleus(22);
        state.Grid.TryPlace(producer);
        AddEmitterToProducer(state, producer);

        state.Advance(1.05);

        var atom = producer.LastProcessed!.Atoms.Single().Atom;
        var singleReward = Quest.RewardBaseMoney + 10 * AtomMoneyCalculator.CalculateMoney(atom);
        Assert.Multiple(() =>
        {
            Assert.That(state.Quests.Quests, Is.Empty);
            Assert.That(state.Money, Is.EqualTo(2 * singleReward));
            Assert.That(producer.OutputBuffer, Is.EqualTo(1));
        });
    }

    [Test]
    public void Advance_ProducedCompound_CompletesAllAtomsAboveQuest()
    {
        var state = new GameStateService { Money = 0 };
        var targetAtom = new Atom(0, 0, 0, 0, 30);
        var quest = new Quest(
            Guid.NewGuid(),
            QuestType.CompoundAllAtomsNucleusAbove,
            10,
            QuestFactory.EncodeTarget(new Compound(targetAtom)),
            12_345);
        state.Quests.Add(quest);
        state.TryActivateQuest(quest.Id, out _);
        AddAtomicFuserNetwork(state, new Atom(20, 1, 0, 0, 20), new Atom(0, 0, 0, 1, 25));

        state.Advance(0.1);

        Assert.Multiple(() =>
        {
            Assert.That(state.Quests.Quests, Is.Empty);
            Assert.That(state.Money, Is.EqualTo(12_345));
        });
    }

    [Test]
    public void TryExploreAtlasNode_CompoundPrize_CompletesExactQuestWithoutConsumingItem()
    {
        var state = new GameStateService { Money = 1000 };
        var target = RandomCompoundFactory.Create(4, new Random(15));
        var quest = new Quest(
            Guid.NewGuid(),
            QuestType.CompoundExact,
            4,
            QuestFactory.EncodeTarget(target),
            20_000);
        state.Quests.Add(quest);
        state.TryActivateQuest(quest.Id, out _);
        state.Atlas.GetNode(1, 0)!.Prize = new AtlasPrize
        {
            Type = AtlasPrizeType.Compound,
            Detail = CompoundFormalNotation.ToNotation(target)
        };

        var explored = state.TryExploreAtlasNode((1, 0), out _, out _, out var error);

        var container = state.Inventory.GetComponent(0) as MatterContainer;
        Assert.That(explored, Is.True, error);
        Assert.Multiple(() =>
        {
            Assert.That(state.Quests.Quests, Is.Empty);
            Assert.That(state.Money, Is.EqualTo(900 + 20_000));
            Assert.That(container, Is.Not.Null);
            Assert.That(container!.Count, Is.EqualTo(1));
            Assert.That(container.Items[0].SameAs(target), Is.True);
        });
    }

    [Test]
    public void TryExploreAtlasNode_CompoundPrize_CompletesAtomCountQuest()
    {
        var state = new GameStateService { Money = 1000 };
        var compound = RandomCompoundFactory.Create(3, new Random(21));
        var quest = new Quest(
            Guid.NewGuid(),
            QuestType.CompoundAtomCountAtLeast,
            3,
            QuestFactory.EncodeTarget(RandomCompoundFactory.Create(3, new Random(22))),
            25_000);
        state.Quests.Add(quest);
        state.TryActivateQuest(quest.Id, out _);
        state.Atlas.GetNode(1, 0)!.Prize = new AtlasPrize
        {
            Type = AtlasPrizeType.Compound,
            Detail = CompoundFormalNotation.ToNotation(compound)
        };

        var explored = state.TryExploreAtlasNode((1, 0), out _, out _, out var error);

        Assert.That(explored, Is.True, error);
        Assert.Multiple(() =>
        {
            Assert.That(state.Quests.Quests, Is.Empty);
            Assert.That(state.Money, Is.EqualTo(900 + 25_000));
        });
    }

    [Test]
    public void CaptureSave_RestoreSave_PreservesStoredAndActiveQuests()
    {
        var state = new GameStateService();
        var stored = QuestFactory.CreateAtomQuest(new Random(30));
        var active = QuestFactory.CreateCompoundQuest(new Random(31));
        state.Quests.Add(stored);
        state.Quests.Add(active);
        state.TryActivateQuest(active.Id, out _);

        var save = GameSaveSerializer.Deserialize(GameSaveSerializer.Serialize(state.CaptureSave()))!;
        var restored = new GameStateService();

        Assert.That(restored.TryRestoreSave(save), Is.True);
        Assert.Multiple(() =>
        {
            Assert.That(restored.GetStoredQuests().Count, Is.EqualTo(1));
            Assert.That(restored.GetActiveQuests().Count, Is.EqualTo(1));
            var restoredActive = restored.Quests.Find(active.Id);
            Assert.That(restoredActive, Is.Not.Null);
            Assert.That(restoredActive!.IsActive, Is.True);
            Assert.That(restoredActive.Type, Is.EqualTo(active.Type));
            Assert.That(restoredActive.Number, Is.EqualTo(active.Number));
            Assert.That(restoredActive.RewardMoney, Is.EqualTo(active.RewardMoney));
            Assert.That(restored.Quests.Find(stored.Id)!.IsActive, Is.False);
        });
    }

    [Test]
    public void TryRestoreSave_LegacySaveWithoutQuests_StartsEmpty()
    {
        var state = new GameStateService();
        state.Quests.Add(QuestFactory.CreateAtomQuest(new Random(40)));

        Assert.That(state.TryRestoreSave(new GameSaveData()), Is.True);
        Assert.That(state.Quests.Quests, Is.Empty);
    }

    [Test]
    public void TryRestoreSave_ExistingMatchingContainer_DoesNotRetroactivelyCompleteQuest()
    {
        var source = new GameStateService();
        var container = new MatterContainer((0, 0));
        var compound = RandomCompoundFactory.Create(3, new Random(50));
        container.TryAdd(compound);
        source.Grid.TryPlace(container);
        var quest = new Quest(
            Guid.NewGuid(),
            QuestType.CompoundExact,
            3,
            QuestFactory.EncodeTarget(compound),
            15_000);
        source.Quests.Add(quest);
        source.TryActivateQuest(quest.Id, out _);
        var save = GameSaveSerializer.Deserialize(GameSaveSerializer.Serialize(source.CaptureSave()))!;

        var restored = new GameStateService();
        Assert.That(restored.TryRestoreSave(save), Is.True);
        restored.Advance(0);

        Assert.Multiple(() =>
        {
            Assert.That(restored.Quests.ActiveCount, Is.EqualTo(1));
            Assert.That(restored.Quests.Find(quest.Id)!.IsActive, Is.True);
            Assert.That(restored.Money, Is.Zero);
        });
    }

    private static void AddEmitterToProducer(GameStateService state, AtomProducer producer)
    {
        var emitterPosition = (producer.Position.X, producer.Position.Y - 1);
        state.Grid.TryPlace(new ElectronEmitter(emitterPosition));
        state.AddConnector(new Connector(
            emitterPosition, PortSide.Bottom, producer.Position, PortSide.Top,
            Array.Empty<(int X, int Y)>(), 0));
    }

    private static void AddAtomicFuserNetwork(GameStateService state, Atom first, Atom second)
    {
        var source1 = new MatterContainer((0, 0));
        source1.TryAdd(new Compound(first));
        var source2 = new MatterContainer((2, 2));
        source2.TryAdd(new Compound(second));
        state.Grid.TryPlace(source1);
        state.Grid.TryPlace(source2);
        state.Grid.TryPlace(new AtomicFuser((2, 0)));
        state.AddConnector(new Connector(
            (0, 0), PortSide.Right, (2, 0), PortSide.Left, Array.Empty<(int X, int Y)>(), 0));
        state.AddConnector(new Connector(
            (2, 2), PortSide.Bottom, (2, 0), PortSide.Top, Array.Empty<(int X, int Y)>(), 1));
    }
}
