// File: GameSaveSerializerTests.cs
// Purpose: Unit tests for component, matter and JSON round-tripping in game saves.
// Part of: Elemental Synthesis - Game Specification

using ElementalSynthesis.Core;
using NUnit.Framework;

namespace ElementalSynthesis.Core.Tests;

[TestFixture]
public class GameSaveSerializerTests
{
    [Test]
    public void Component_RoundTrip_PreservesConfigurationRotationAndLock()
    {
        var filter = new ElectronFilterComponent((3, -2), rotation: 90)
        {
            TimeReductionLevel = 7,
            TopMode = "exact",
            TopValue = 2,
            RightMode = "less",
            RightValue = 3,
            BottomMode = "more",
            BottomValue = 1,
            LeftMode = "any",
            IsLocked = true
        };

        var restored = GameSaveSerializer.RestoreComponent(
            GameSaveSerializer.CaptureComponent(filter));
        var restoredFilter = restored as ElectronFilterComponent;

        Assert.That(restoredFilter, Is.Not.Null);
        Assert.That(restored.TypeId, Is.EqualTo("EF"));
        Assert.That(restored.Position, Is.EqualTo((3, -2)));
        Assert.That(restored.Rotation, Is.EqualTo(90));
        Assert.That(restored.IsLocked, Is.True);
        Assert.That(restoredFilter!.TimeReductionLevel, Is.EqualTo(7));
        Assert.That(restoredFilter.TopMode, Is.EqualTo("exact"));
        Assert.That(restoredFilter.TopValue, Is.EqualTo(2));
        Assert.That(restoredFilter.RightMode, Is.EqualTo("less"));
        Assert.That(restoredFilter.BottomMode, Is.EqualTo("more"));
        Assert.That(restoredFilter.LeftMode, Is.EqualTo("any"));
    }

    [Test]
    public void Container_RoundTrip_PreservesCapacityAndStoredMatter()
    {
        var container = new MatterContainer((4, 5), rotation: 180, capacity: 3);
        container.TryAdd(new Compound(new Atom(1, 2, 3, 4, 17)));
        var compound = new Compound("*-*");
        compound.Atoms.Add(new PositionedAtom(new Atom(1, 2, 0, 0, 7), 2, 3));
        compound.Atoms.Add(new PositionedAtom(new Atom(0, 0, 3, 2, 12), 3, 3));
        compound.Bonds.Add(new CompoundBond((2, 3), (3, 3), 3));
        container.TryAdd(compound);

        var restored = GameSaveSerializer.RestoreComponent(
            GameSaveSerializer.CaptureComponent(container));
        var restoredContainer = restored as MatterContainer;

        Assert.That(restoredContainer, Is.Not.Null);
        Assert.That(restoredContainer!.Count, Is.EqualTo(2));
        Assert.That(restoredContainer.Capacity, Is.EqualTo(3));
        Assert.That(restoredContainer.Rotation, Is.EqualTo(180));
        var restoredCompound = restoredContainer.Items.Single(item => item.Atoms.Count == 2);
        Assert.That(restoredCompound.SameAs(compound), Is.True);
        Assert.That(restoredCompound.Bonds.Single().Strength, Is.EqualTo(3));
    }

    [Test]
    public void Container_RoundTrip_PreservesAlarmIdentityConfigurationAndLatchedState()
    {
        var container = new MatterContainer((4, 5), capacity: 3);
        var latched = new ContainerAlarm(ContainerAlarmCondition.CountGreaterThan, 0);
        container.AddAlarm(latched);
        container.TryAdd(new Compound(new Atom(1, 0, 0, 0, 17)));
        var waiting = new ContainerAlarm(ContainerAlarmCondition.IsNotEmpty);
        container.AddAlarm(waiting);

        var restored = (MatterContainer)GameSaveSerializer.RestoreComponent(
            GameSaveSerializer.CaptureComponent(container));

        var restoredLatched = restored.Alarms.Single(alarm => alarm.Id == latched.Id);
        var restoredWaiting = restored.Alarms.Single(alarm => alarm.Id == waiting.Id);
        Assert.Multiple(() =>
        {
            Assert.That(restored.Count, Is.EqualTo(1));
            Assert.That(restoredLatched.Condition, Is.EqualTo(ContainerAlarmCondition.CountGreaterThan));
            Assert.That(restoredLatched.Threshold, Is.Zero);
            Assert.That(restoredLatched.IsTriggered, Is.True);
            Assert.That(restoredWaiting.IsTriggered, Is.False,
                "Restoring contents must not evaluate a newly configured, inactive alarm.");
        });
    }

    [Test]
    public void Json_RoundTrip_PreservesGridConnectorsInventoryAndTech()
    {
        var data = new GameSaveData
        {
            Money = 123.5,
            Atoms = 9,
            GridComponents =
            {
                GameSaveSerializer.CaptureComponent(new ElectronEmitter((1, 2)))
            },
            Connectors =
            {
                GameSaveSerializer.CaptureConnector(new Connector(
                    (1, 2), PortSide.Right, (4, 2), PortSide.Left, new[] { (2, 2), (3, 2) }, 1))
            },
            InventorySlots =
            {
                GameSaveSerializer.CaptureComponent(new MatterContainer((0, 0), capacity: 10)),
                null
            },
            TechNodes =
            {
                new GameSaveData.TechNodeData
                {
                    Id = "ee_unlock", IsUnlocked = true, IsPurchased = true, CurrentLevel = 1
                }
            }
        };

        var restored = GameSaveSerializer.Deserialize(GameSaveSerializer.Serialize(data));

        Assert.That(restored, Is.Not.Null);
        Assert.That(restored!.Money, Is.EqualTo(123.5));
        Assert.That(restored.Atoms, Is.EqualTo(9));
        Assert.That(restored.GridComponents, Has.Count.EqualTo(1));
        Assert.That(restored.Connectors, Has.Count.EqualTo(1));
        Assert.That(restored.Connectors[0].Cells.Select(cell => (cell.X, cell.Y)),
            Is.EqualTo(new[] { (2, 2), (3, 2) }));
        Assert.That(restored.Connectors[0].OutputIndex, Is.EqualTo(1));
        Assert.That(restored.InventorySlots, Has.Count.EqualTo(2));
        Assert.That(restored.InventorySlots[1], Is.Null);
        Assert.That(restored.TechNodes[0].IsPurchased, Is.True);
    }

    [Test]
    public void RestoreComponent_UnknownTypeId_ThrowsArgumentException()
    {
        var data = new GameSaveData.ComponentData { TypeId = "NOT_A_COMPONENT" };

        Assert.Throws<ArgumentException>(() => GameSaveSerializer.RestoreComponent(data));
    }

    [Test]
    public void RestoreComponent_TamperedPortLayout_ThrowsArgumentException()
    {
        var data = GameSaveSerializer.CaptureComponent(new ElectronEmitter((0, 0)));
        data.Outputs = new GameSaveData.PortData();

        Assert.Throws<ArgumentException>(() => GameSaveSerializer.RestoreComponent(data));
    }

    [Test]
    public void RestoreComponent_TamperedConnectorLimit_ThrowsArgumentException()
    {
        var data = GameSaveSerializer.CaptureComponent(new MatterContainer((0, 0)));
        data.MaxConnectors = 99;

        Assert.Throws<ArgumentException>(() => GameSaveSerializer.RestoreComponent(data));
    }

    [Test]
    public void RestoreConnector_InvalidPortSide_ThrowsArgumentException()
    {
        var data = GameSaveSerializer.CaptureConnector(new Connector(
            (0, 0), PortSide.Right, (2, 0), PortSide.Left, new[] { (1, 0) }));
        data.FromSide = 99;

        Assert.Throws<ArgumentException>(() => GameSaveSerializer.RestoreConnector(data));
    }

    [Test]
    public void Matter_RoundTrip_PreservesAtomsElectronsAndBonds()
    {
        var compound = new Compound("*-*");
        compound.Atoms.Add(new PositionedAtom(new Atom(1, 2, 3, 4, 9), 0, 0));
        compound.Atoms.Add(new PositionedAtom(new Atom(4, 3, 2, 1, 5), 1, 0));
        compound.Bonds.Add(new CompoundBond((0, 0), (1, 0), 2));

        var restored = GameSaveSerializer.RestoreMatter(
            GameSaveSerializer.CaptureMatter(compound));

        Assert.That(restored.SameAs(compound), Is.True);
        Assert.That(restored.Atoms.Select(atom => atom.Atom.NucleusNumber),
            Is.EquivalentTo(new[] { 9, 5 }));
    }
}
