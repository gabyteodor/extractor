// File: BlueprintFileStoreTests.cs
// Purpose: Round-trip tests for blueprint JSON persistence.
// Part of: Elemental Synthesis - Game Specification

using System;
using System.IO;
using System.Linq;
using ElementalSynthesis.Core;

namespace ElementalSynthesis.Core.Tests;

[TestFixture]
public class BlueprintFileStoreTests
{
    private string _path = string.Empty;

    [SetUp]
    public void SetUp() =>
        _path = Path.Combine(Path.GetTempPath(), $"elemental-blueprints-{Guid.NewGuid():N}.json");

    [TearDown]
    public void TearDown()
    {
        if (File.Exists(_path)) File.Delete(_path);
    }

    private static BlueprintComponent Capture(Component component, int offsetX = 0, int offsetY = 0) =>
        new(ComponentCloner.CreateFreshCopy(component, (0, 0)), offsetX, offsetY);

    [Test]
    public void SaveAndLoad_RoundTripsEveryComponentConfiguration()
    {
        var emitter = new ElectronEmitter((0, 0));
        emitter.Upgrade();
        emitter.Upgrade();

        var stabilizer = new CoreStabilizer((0, 0)) { ElementType = 7 };
        stabilizer.SetOutputSide(PortSide.Right);

        var electronFilter = new ElectronFilterComponent((0, 0))
        {
            TimeReductionLevel = 4,
            TopMode = "exact", TopValue = 4,
            RightMode = "less", RightValue = 3,
            BottomMode = "more", BottomValue = 2,
            LeftMode = "exact", LeftValue = 1
        };

        var nucleusFilter = new NucleusFilterComponent((0, 0))
        {
            TimeReductionLevel = 6, Mode = "more", Value = 42
        };

        var shapeFilter = new CompoundShapeFilter((0, 0)) { MatchMode = CompoundShapeFilter.ContainsMode };
        shapeFilter.SetLinks(new[] { new ShapeLink((0, 0), (1, 0), 3), new ShapeLink((1, 0), (1, 1)) });

        var blueprint = new Blueprint("Configured", new[]
        {
            Capture(emitter, 0, 0),
            Capture(stabilizer, 1, 0),
            Capture(electronFilter, 2, 0),
            Capture(nucleusFilter, 3, 0),
            Capture(new CompoundNumberFilter((0, 0)) { TimeReductionLevel = 2, Mode = "exact", Value = 12 }, 4, 0),
            Capture(new CompoundLengthFilter((0, 0)) { Mode = "less", Value = 3 }, 5, 0),
            Capture(new CompoundBoundFilter((0, 0)) { Mode = "more", Value = 2 }, 6, 0),
            Capture(shapeFilter, 7, 0),
            Capture(new AtomAcceleratorComponent((0, 0)) { TimeReductionLevel = 9 }, 8, 0),
            Capture(new RotatorComponent((0, 0)) { Direction = "counterclockwise" }, 9, 0)
        });

        Assert.That(BlueprintFileStore.Save(new[] { blueprint }, _path), Is.True);
        var loaded = BlueprintFileStore.Load(_path);

        Assert.That(loaded, Has.Count.EqualTo(1));
        Assert.That(loaded[0].Name, Is.EqualTo("Configured"));
        var components = loaded[0].Components;
        Assert.That(components, Has.Count.EqualTo(10));
        Assert.That(components.Select(component => (component.OffsetX, component.OffsetY)),
            Is.EqualTo(new[] { (0, 0), (1, 0), (2, 0), (3, 0), (4, 0), (5, 0), (6, 0), (7, 0), (8, 0), (9, 0) }));

        Assert.That(((ElectronEmitter)components[0].Template).UpgradeLevel, Is.EqualTo(3));

        var loadedStabilizer = (CoreStabilizer)components[1].Template;
        Assert.That(loadedStabilizer.ElementType, Is.EqualTo(7));
        Assert.That(loadedStabilizer.OutputSide, Is.EqualTo(PortSide.Right));
        Assert.That(loadedStabilizer.Outputs, Is.EqualTo((0, 1, 0, 0)));

        var loadedElectronFilter = (ElectronFilterComponent)components[2].Template;
        Assert.That(loadedElectronFilter.TimeReductionLevel, Is.EqualTo(4));
        Assert.That(loadedElectronFilter.TopMode, Is.EqualTo("exact"));
        Assert.That(loadedElectronFilter.TopValue, Is.EqualTo(4));
        Assert.That(loadedElectronFilter.RightMode, Is.EqualTo("less"));
        Assert.That(loadedElectronFilter.RightValue, Is.EqualTo(3));
        Assert.That(loadedElectronFilter.BottomMode, Is.EqualTo("more"));
        Assert.That(loadedElectronFilter.BottomValue, Is.EqualTo(2));
        Assert.That(loadedElectronFilter.LeftMode, Is.EqualTo("exact"));
        Assert.That(loadedElectronFilter.LeftValue, Is.EqualTo(1));

        var loadedNucleusFilter = (NucleusFilterComponent)components[3].Template;
        Assert.That(loadedNucleusFilter.TimeReductionLevel, Is.EqualTo(6));
        Assert.That(loadedNucleusFilter.Mode, Is.EqualTo("more"));
        Assert.That(loadedNucleusFilter.Value, Is.EqualTo(42));

        var loadedNumberFilter = (CompoundNumberFilter)components[4].Template;
        Assert.That(loadedNumberFilter.TimeReductionLevel, Is.EqualTo(2));
        Assert.That(loadedNumberFilter.Mode, Is.EqualTo("exact"));
        Assert.That(loadedNumberFilter.Value, Is.EqualTo(12));

        var loadedLengthFilter = (CompoundLengthFilter)components[5].Template;
        Assert.That(loadedLengthFilter.Mode, Is.EqualTo("less"));
        Assert.That(loadedLengthFilter.Value, Is.EqualTo(3));

        var loadedBoundFilter = (CompoundBoundFilter)components[6].Template;
        Assert.That(loadedBoundFilter.Mode, Is.EqualTo("more"));
        Assert.That(loadedBoundFilter.Value, Is.EqualTo(2));

        var loadedShapeFilter = (CompoundShapeFilter)components[7].Template;
        Assert.That(loadedShapeFilter.MatchMode, Is.EqualTo(CompoundShapeFilter.ContainsMode));
        Assert.That(loadedShapeFilter.Links, Has.Count.EqualTo(2));
        Assert.That(loadedShapeFilter.Links[0].From, Is.EqualTo((0, 0)));
        Assert.That(loadedShapeFilter.Links[0].To, Is.EqualTo((1, 0)));
        Assert.That(loadedShapeFilter.Links[0].Strength, Is.EqualTo(3));
        Assert.That(loadedShapeFilter.Links[1].Strength, Is.EqualTo(ShapeLink.AnyStrength));

        Assert.That(((AtomAcceleratorComponent)components[8].Template).TimeReductionLevel, Is.EqualTo(9));
        Assert.That(((RotatorComponent)components[9].Template).Direction, Is.EqualTo("counterclockwise"));
    }

    [Test]
    public void SaveAndLoad_Container_KeepsCapacityButNotContents()
    {
        var container = new MatterContainer((0, 0), capacity: 80);
        container.TryAdd(new Compound(new Atom(1, 0, 0, 0, 3)));
        container.IsLocked = true;

        var blueprint = new Blueprint("Container", new[] { new BlueprintComponent(container, 0, 0) });

        Assert.That(BlueprintFileStore.Save(new[] { blueprint }, _path), Is.True);
        var loaded = (MatterContainer)BlueprintFileStore.Load(_path)[0].Components[0].Template;

        Assert.That(loaded.Capacity, Is.EqualTo(80));
        Assert.That(loaded.Items, Is.Empty);
        Assert.That(loaded.IsLocked, Is.False);
        Assert.That(loaded.State, Is.EqualTo(ComponentState.Idle));
    }

    [Test]
    public void SaveAndLoad_Container_KeepsAlarmConfigurationButNotTriggeredState()
    {
        var container = new MatterContainer((0, 0));
        var original = new ContainerAlarm(ContainerAlarmCondition.CountGreaterThan, 0);
        container.AddAlarm(original);
        container.TryAdd(new Compound(new Atom(1, 0, 0, 0, 3)));
        var blueprint = new Blueprint("Container alarm", new[] { new BlueprintComponent(container, 0, 0) });

        Assert.That(BlueprintFileStore.Save(new[] { blueprint }, _path), Is.True);
        var loaded = (MatterContainer)BlueprintFileStore.Load(_path)[0].Components[0].Template;

        var alarm = loaded.Alarms.Single();
        Assert.Multiple(() =>
        {
            Assert.That(alarm.Id, Is.Not.EqualTo(original.Id));
            Assert.That(alarm.Condition, Is.EqualTo(ContainerAlarmCondition.CountGreaterThan));
            Assert.That(alarm.Threshold, Is.Zero);
            Assert.That(alarm.IsTriggered, Is.False);
            Assert.That(loaded.Items, Is.Empty);
        });
    }

    [Test]
    public void SaveAndLoad_RoundTripsConnectorsWithOffsetsAndCells()
    {
        var blueprint = new Blueprint(
            "Connected",
            new[] { Capture(new ElectronEmitter((0, 0)), 0, 0), Capture(new AtomProducer((2, 0)), 2, 0) },
            new[]
            {
                new BlueprintConnector(0, 0, PortSide.Right, 2, 0, PortSide.Left,
                    new[] { (1, 0) }, 1)
            });

        Assert.That(BlueprintFileStore.Save(new[] { blueprint }, _path), Is.True);
        var connector = BlueprintFileStore.Load(_path)[0].Connectors.Single();

        Assert.That(connector.FromOffsetX, Is.EqualTo(0));
        Assert.That(connector.FromOffsetY, Is.EqualTo(0));
        Assert.That(connector.FromSide, Is.EqualTo(PortSide.Right));
        Assert.That(connector.ToOffsetX, Is.EqualTo(2));
        Assert.That(connector.ToOffsetY, Is.EqualTo(0));
        Assert.That(connector.ToSide, Is.EqualTo(PortSide.Left));
        Assert.That(connector.Cells, Is.EqualTo(new[] { (1, 0) }));
        Assert.That(connector.OutputIndex, Is.EqualTo(1));
    }

    [Test]
    public void Save_MultipleBlueprints_KeepsThemAll()
    {
        var first = new Blueprint("First", new[] { Capture(new ElectronEmitter((0, 0))) });
        var second = new Blueprint("Second", new[] { Capture(new RotatorComponent((0, 0))) });

        Assert.That(BlueprintFileStore.Save(new[] { first, second }, _path), Is.True);
        var loaded = BlueprintFileStore.Load(_path);

        Assert.That(loaded.Select(blueprint => blueprint.Name), Is.EqualTo(new[] { "First", "Second" }));
        Assert.That(loaded[1].Components[0].Template, Is.InstanceOf<RotatorComponent>());
    }

    [Test]
    public void Load_MissingFile_ReturnsEmpty() =>
        Assert.That(BlueprintFileStore.Load(_path), Is.Empty);

    [Test]
    public void Load_InvalidJson_ReturnsEmpty()
    {
        File.WriteAllText(_path, "{ not json");

        Assert.That(BlueprintFileStore.Load(_path), Is.Empty);
    }

    [Test]
    public void Load_UnknownComponentType_SkipsThatBlueprint()
    {
        File.WriteAllText(_path, """
            {
              "blueprints": [
                { "name": "Bad", "components": [ { "typeId": "NOPE" } ] },
                { "name": "Good", "components": [ { "typeId": "EE", "maxConnectors": 4, "outputs": { "top": 1, "right": 1, "bottom": 1, "left": 1 } } ] }
              ]
            }
            """);

        var loaded = BlueprintFileStore.Load(_path);

        Assert.That(loaded.Select(blueprint => blueprint.Name), Is.EqualTo(new[] { "Good" }));
        Assert.That(loaded[0].Components[0].Template, Is.InstanceOf<ElectronEmitter>());
    }

    [Test]
    public void Load_TamperedConnectorLimit_SkipsThatBlueprint()
    {
        File.WriteAllText(_path, """
            {
              "blueprints": [
                {
                  "name": "Bad",
                  "components": [
                    {
                      "typeId": "CON",
                      "maxConnectors": 99,
                      "inputs": { "top": 1, "right": 1, "bottom": 1, "left": 1 },
                      "outputs": { "top": 1, "right": 1, "bottom": 1, "left": 1 }
                    }
                  ]
                }
              ]
            }
            """);

        Assert.That(BlueprintFileStore.Load(_path), Is.Empty);
    }

    [Test]
    public void Load_IncompatibleConnectorNetwork_SkipsThatBlueprint()
    {
        var blueprint = new Blueprint(
            "Bad",
            new[]
            {
                Capture(new ElectronEmitter((0, 0))),
                Capture(new MatterContainer((1, 0)), 1, 0)
            },
            new[] { new BlueprintConnector(0, 0, PortSide.Right, 1, 0, PortSide.Left) });
        Assert.That(BlueprintFileStore.Save(new[] { blueprint }, _path), Is.True);

        var loaded = BlueprintFileStore.Load(_path);

        Assert.That(loaded, Is.Empty);
    }
}
