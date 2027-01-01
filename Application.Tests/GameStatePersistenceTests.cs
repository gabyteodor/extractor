// File: GameStatePersistenceTests.cs
// Purpose: Unit tests for capturing and restoring a player's full game state.
// Part of: Elemental Synthesis - Game Specification

using ElementalSynthesis.Application.Services;
using ElementalSynthesis.Core;
using NUnit.Framework;

namespace ElementalSynthesis.Application.Tests;

[TestFixture]
public class GameStatePersistenceTests
{
    [Test]
    public void CaptureSave_RestoreSave_RoundTripsProgress()
    {
        var state = CreateRichState();

        var save = state.CaptureSave();
        // The snapshot must survive the on-disk JSON format too.
        save = GameSaveSerializer.Deserialize(GameSaveSerializer.Serialize(save));
        var restored = new GameStateService();

        var result = restored.TryRestoreSave(save);

        Assert.That(result, Is.True);
        Assert.That(restored.Money, Is.EqualTo(state.Money));
        Assert.That(restored.Atoms, Is.EqualTo(state.Atoms));
        Assert.That(restored.Grid.Count, Is.EqualTo(state.Grid.Count));
        Assert.That(restored.Connectors, Has.Count.EqualTo(state.Connectors.Count));

        var restoredContainer = restored.Grid.GetAt(-3, 0) as MatterContainer;
        Assert.That(restoredContainer, Is.Not.Null);
        Assert.That(restoredContainer!.Count, Is.EqualTo(2));

        Assert.That(restored.Inventory.CurrentSlots, Is.EqualTo(1));
        var inventoryContainer = restored.Inventory.GetComponent(0) as MatterContainer;
        Assert.That(inventoryContainer, Is.Not.Null);
        Assert.That(inventoryContainer!.Count, Is.EqualTo(1));

        Assert.That(restored.TechTree.GetNode("ee_unlock")!.IsPurchased, Is.True);
        Assert.That(restored.TechTree.GetNode("ef_time_reduction")!.CurrentLevel, Is.EqualTo(3));
        Assert.That(restored.Inventory.Slots, Has.Length.EqualTo(11));
    }

    [Test]
    public void RestoreSave_AppliesTechDerivedTimeReduction()
    {
        var state = CreateRichState();
        var restored = new GameStateService();

        restored.TryRestoreSave(state.CaptureSave());

        var filter = restored.Grid.Components.OfType<ElectronFilterComponent>().Single();
        Assert.That(filter.TimeReductionLevel, Is.EqualTo(3));
    }

    [Test]
    public void TryRestoreSave_Null_ReturnsFalse()
    {
        var state = new GameStateService(includeStarterNetwork: true);

        Assert.That(state.TryRestoreSave(null), Is.False);
    }

    [Test]
    public void TryRestoreSave_CorruptComponent_LeavesStateUnchanged()
    {
        var state = new GameStateService(includeStarterNetwork: true) { Money = 99 };
        var gridBefore = state.Grid.Count;
        var badSave = new GameSaveData
        {
            GridComponents =
            {
                new GameSaveData.ComponentData { TypeId = "NOT_A_COMPONENT" }
            }
        };

        var result = state.TryRestoreSave(badSave);

        Assert.That(result, Is.False);
        Assert.That(state.Money, Is.EqualTo(99));
        Assert.That(state.Grid.Count, Is.EqualTo(gridBefore));
    }

    [Test]
    public void TryRestoreSave_OverlappingComponents_LeavesStateUnchanged()
    {
        var state = new GameStateService(includeStarterNetwork: true) { Money = 99 };
        var gridBefore = state.Grid.Count;
        var save = new GameSaveData
        {
            GridComponents =
            {
                SavedComponent(new ElectronEmitter((5, 5))),
                SavedComponent(new ElectronEmitter((5, 5)))
            }
        };

        var result = state.TryRestoreSave(save);

        Assert.That(result, Is.False);
        Assert.That(state.Money, Is.EqualTo(99));
        Assert.That(state.Grid.Count, Is.EqualTo(gridBefore));
    }

    [Test]
    public void CaptureSave_EmptyState_ProducesEmptySnapshot()
    {
        var state = new GameStateService();

        var save = state.CaptureSave();

        Assert.That(save.GridComponents, Is.Empty);
        Assert.That(save.InventorySlots, Is.All.Null);
        Assert.That(save.InventorySlots, Is.Not.Empty);
        Assert.That(save.Connectors, Is.Empty);
        Assert.That(save.TechNodes, Is.Not.Empty);
    }

    [Test]
    public void RestoreSave_EmptySnapshot_ClearsPreviousState()
    {
        var state = new GameStateService(includeStarterNetwork: true) { Money = 500 };

        var result = state.TryRestoreSave(new GameSaveData());

        Assert.That(result, Is.True);
        Assert.That(state.Grid.Count, Is.Zero);
        Assert.That(state.Money, Is.Zero);
    }

    [Test]
    public void CaptureSave_RestoreSave_PreservesOutputRolesAndOrder()
    {
        var state = new GameStateService();
        state.Grid.TryPlace(new PatternMatch((0, 0)));
        state.Grid.TryPlace(new MatterContainer((2, 0)));
        state.Grid.TryPlace(new MatterContainer((0, 2)));
        state.AddConnector(new Connector(
            (0, 0), PortSide.Right, (2, 0), PortSide.Left, new[] { (1, 0) }, 1));
        state.AddConnector(new Connector(
            (0, 0), PortSide.Bottom, (0, 2), PortSide.Top, new[] { (0, 1) }, 2));

        var save = GameSaveSerializer.Deserialize(GameSaveSerializer.Serialize(state.CaptureSave()));
        var restored = new GameStateService();

        Assert.That(restored.TryRestoreSave(save), Is.True);
        Assert.That(restored.Connectors, Has.Count.EqualTo(2));
        Assert.That(restored.Connectors[0].To, Is.EqualTo((2, 0)));
        Assert.That(restored.Connectors[0].OutputIndex, Is.EqualTo(1));
        Assert.That(restored.Connectors[1].To, Is.EqualTo((0, 2)));
        Assert.That(restored.Connectors[1].OutputIndex, Is.EqualTo(2));
    }

    [Test]
    public void CaptureSave_RestoreSave_PreservesCodex()
    {
        var state = new GameStateService();
        var chain = Chain(3);
        state.Codex.Add(chain);
        state.Codex.Add(chain);

        var save = GameSaveSerializer.Deserialize(GameSaveSerializer.Serialize(state.CaptureSave()));
        var restored = new GameStateService();

        Assert.That(restored.TryRestoreSave(save), Is.True);
        var entries = restored.GetCodexEntries();
        Assert.That(entries, Has.Count.EqualTo(1));
        Assert.That(entries[0].Compound.SameAs(chain), Is.True);
        Assert.That(entries[0].FoundCount, Is.EqualTo(2));
    }

    [Test]
    public void TryRestoreSave_LegacySaveWithoutCodex_StartsEmpty()
    {
        var state = new GameStateService();
        state.Codex.Add(Chain(3));
        var save = new GameSaveData();

        Assert.That(state.TryRestoreSave(save), Is.True);
        Assert.That(state.GetCodexEntries(), Is.Empty);
    }

    [Test]
    public void TryRestoreSave_LegacyConnectors_FillOutputSlotsInListOrder()
    {
        var save = new GameSaveData
        {
            GridComponents =
            {
                SavedComponent(new PatternMatch((0, 0))),
                SavedComponent(new MatterContainer((2, 0))),
                SavedComponent(new MatterContainer((0, 2))),
                SavedComponent(new MatterContainer((0, -2)))
            },
            Connectors =
            {
                SavedConnector(0, 0, PortSide.Right, 2, 0, PortSide.Left, 1, 0),
                SavedConnector(0, 0, PortSide.Bottom, 0, 2, PortSide.Top, 0, 1),
                SavedConnector(0, 0, PortSide.Top, 0, -2, PortSide.Bottom, 0, -1)
            }
        };
        var state = new GameStateService();

        var result = state.TryRestoreSave(save);

        Assert.That(result, Is.True);
        Assert.That(state.Connectors.Select(connector => connector.OutputIndex),
            Is.EqualTo(new[] { 0, 1, 2 }));
    }

    [Test]
    public void TryRestoreSave_LegacyConnector_SkipsExplicitlyOccupiedOutputSlot()
    {
        var save = new GameSaveData
        {
            GridComponents =
            {
                SavedComponent(new PatternMatch((0, 0))),
                SavedComponent(new MatterContainer((2, 0))),
                SavedComponent(new MatterContainer((0, 2))),
                SavedComponent(new MatterContainer((0, -2)))
            },
            Connectors =
            {
                SavedConnector(0, 0, PortSide.Right, 2, 0, PortSide.Left, 1, 0),
                SavedConnector(0, 0, PortSide.Bottom, 0, 2, PortSide.Top, 0, 1, 0)
            }
        };
        var state = new GameStateService();

        var result = state.TryRestoreSave(save);

        Assert.That(result, Is.True);
        Assert.That(state.Connectors[0].OutputIndex, Is.EqualTo(1));
        Assert.That(state.Connectors[1].OutputIndex, Is.EqualTo(0));
    }

    [Test]
    public void TryRestoreSave_LegacyLockedRootUnlocks_RemainVisible()
    {
        var save = new GameSaveData
        {
            TechNodes =
            {
                new GameSaveData.TechNodeData { Id = "ee_unlock", IsUnlocked = false },
                new GameSaveData.TechNodeData { Id = "cs_unlock", IsUnlocked = false }
            }
        };
        var state = new GameStateService();

        var result = state.TryRestoreSave(save);

        Assert.That(result, Is.True);
        Assert.That(state.TechTree.GetNode("ee_unlock")!.IsUnlocked, Is.True);
        Assert.That(state.TechTree.GetNode("cs_unlock")!.IsUnlocked, Is.True);
    }

    [Test]
    public void TryRestoreSave_LegacySaveWithPurchasedPrerequisites_UnlocksSchematixNode()
    {
        var save = new GameSaveData
        {
            TechNodes =
            {
                new GameSaveData.TechNodeData
                {
                    Id = "ee_unlock", IsUnlocked = true, IsPurchased = true, CurrentLevel = 1
                },
                new GameSaveData.TechNodeData
                {
                    Id = "cs_unlock", IsUnlocked = true, IsPurchased = true, CurrentLevel = 1
                },
                new GameSaveData.TechNodeData
                {
                    Id = TechTree.SchematixId, IsUnlocked = false, IsPurchased = false
                }
            }
        };
        var state = new GameStateService();

        var result = state.TryRestoreSave(save);

        Assert.That(result, Is.True);
        Assert.That(state.TechTree.GetNode(TechTree.SchematixId)!.IsUnlocked, Is.True);
        Assert.That(state.TechTree.GetUnlockedNodes().Select(node => node.Id),
            Does.Contain(TechTree.SchematixId));
    }

    [Test]
    public void TryRestoreSave_InvalidConnectorSide_LeavesStateUnchanged()
    {
        var save = CreateValidConnectorSave();
        save.Connectors[0].FromSide = 99;

        AssertRestoreRejectedLeavesStateUnchanged(save);
    }

    [Test]
    public void TryRestoreSave_MissingConnectorEndpoint_LeavesStateUnchanged()
    {
        var save = CreateValidConnectorSave();
        save.Connectors[0].ToX = 9;

        AssertRestoreRejectedLeavesStateUnchanged(save);
    }

    [Test]
    public void TryRestoreSave_ConnectorThroughComponent_LeavesStateUnchanged()
    {
        var save = CreateValidConnectorSave();
        save.GridComponents.Add(SavedComponent(new MatterContainer((1, 0))));

        AssertRestoreRejectedLeavesStateUnchanged(save);
    }

    [Test]
    public void TryRestoreSave_DuplicateConnector_LeavesStateUnchanged()
    {
        var save = CreateValidConnectorSave();
        save.Connectors.Add(save.Connectors[0]);

        AssertRestoreRejectedLeavesStateUnchanged(save);
    }

    [Test]
    public void TryRestoreSave_IncompatibleConnector_LeavesStateUnchanged()
    {
        var save = CreateValidConnectorSave();
        var stabilizer = new CoreStabilizer((0, 0));
        stabilizer.SetOutputSide(PortSide.Right);
        save.GridComponents[0] = SavedComponent(stabilizer);

        AssertRestoreRejectedLeavesStateUnchanged(save);
    }

    [Test]
    public void TryRestoreSave_InvalidOutputRole_LeavesStateUnchanged()
    {
        var save = CreateValidConnectorSave();
        save.Connectors[0].OutputIndex = 99;

        AssertRestoreRejectedLeavesStateUnchanged(save);
    }

    private static GameSaveData CreateValidConnectorSave()
    {
        var save = new GameSaveData
        {
            GridComponents =
            {
                SavedComponent(new AtomProducer((0, 0))),
                SavedComponent(new MatterContainer((2, 0)))
            }
        };
        save.Connectors.Add(GameSaveSerializer.CaptureConnector(new Connector(
            (0, 0), PortSide.Right, (2, 0), PortSide.Left, new[] { (1, 0) }, 0)));
        return save;
    }

    private static void AssertRestoreRejectedLeavesStateUnchanged(GameSaveData save)
    {
        var state = new GameStateService(includeStarterNetwork: true) { Money = 99 };
        var gridCount = state.Grid.Count;
        var connectorCount = state.Connectors.Count;

        var result = state.TryRestoreSave(save);

        Assert.That(result, Is.False);
        Assert.That(state.Money, Is.EqualTo(99));
        Assert.That(state.Grid.Count, Is.EqualTo(gridCount));
        Assert.That(state.Connectors, Has.Count.EqualTo(connectorCount));
    }

    private static GameSaveData.ComponentData SavedComponent(Component component) =>
        GameSaveSerializer.CaptureComponent(component);

    private static GameSaveData.ConnectorData SavedConnector(
        int fromX, int fromY, PortSide fromSide,
        int toX, int toY, PortSide toSide,
        int cellX, int cellY,
        int outputIndex = Connector.UnspecifiedOutputIndex) => new()
    {
        FromX = fromX,
        FromY = fromY,
        FromSide = (int)fromSide,
        ToX = toX,
        ToY = toY,
        ToSide = (int)toSide,
        OutputIndex = outputIndex,
        Cells = { new GameSaveData.CellData { X = cellX, Y = cellY } }
    };

    private static Compound Chain(int length)
    {
        var compound = new Compound("*-*");
        for (var index = 0; index < length; index++)
        {
            var right = index < length - 1 ? 1 : 0;
            var left = index > 0 ? 1 : 0;
            compound.Atoms.Add(new PositionedAtom(new Atom(0, right, 0, left, 1), index, 0));
            if (index > 0)
                compound.Bonds.Add(new CompoundBond((index - 1, 0), (index, 0), 1));
        }
        return compound;
    }

    private static GameStateService CreateRichState()
    {
        var state = new GameStateService(includeStarterNetwork: true)
        {
            Money = 1234.5,
            Atoms = 42
        };

        state.TechTree.GetNode("ee_unlock")!.IsPurchased = true;
        state.TechTree.GetNode("ee_unlock")!.IsUnlocked = true;
        state.TechTree.GetNode("ef_time_reduction")!.IsPurchased = true;
        state.TechTree.GetNode("ef_time_reduction")!.CurrentLevel = 3;
        state.TechTree.GetNode("inventory11")!.IsPurchased = true;

        var filter = new ElectronFilterComponent((-5, 0)) { TimeReductionLevel = 1 };
        state.Grid.TryPlace(filter);

        var container = new MatterContainer((-3, 0), capacity: 50);
        container.TryAdd(new Compound(new Atom(1, 2, 3, 4, 17)));
        container.TryAdd(new Compound(new Atom(0, 1, 0, 1, 8)));
        state.Grid.TryPlace(container);

        var inventoryContainer = new MatterContainer((0, 0), capacity: 50);
        inventoryContainer.TryAdd(new Compound(new Atom(2, 0, 0, 0, 6)));
        state.Inventory.AddComponent(inventoryContainer);

        return state;
    }
}
