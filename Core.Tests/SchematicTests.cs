// File: SchematicTests.cs
// Purpose: Unit tests for schematic analysis, validation and persistence.
// Spec: Section 10 - Schematix feature
// Part of: Elemental Synthesis - Game Specification

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using ElementalSynthesis.Core;
using NUnit.Framework;

namespace ElementalSynthesis.Core.Tests;

[TestFixture]
public class SchematicTests
{
    private static Schematic CreateConnectedSchematic(Component? emitter = null)
    {
        var ee = emitter ?? new ElectronEmitter((0, 0));
        return new Schematic(
            "Atom line",
            new[]
            {
                new BlueprintComponent(ee, 0, 0),
                new BlueprintComponent(new AtomProducer((0, 0)), 1, 0),
                new BlueprintComponent(new MatterContainer((0, 0)), 2, 2)
            },
            new[]
            {
                new BlueprintConnector(0, 0, PortSide.Right, 1, 0, PortSide.Left, Array.Empty<(int X, int Y)>(), 0),
                new BlueprintConnector(1, 0, PortSide.Right, 2, 2, PortSide.Left, new[] { (2, 1) }, 0)
            },
            "seller-1",
            250,
            id: "schematic-1",
            listedAt: new DateTimeOffset(2026, 1, 2, 3, 4, 5, TimeSpan.Zero));
    }

    [Test]
    public void Schematic_FootprintAndDerivedData_AreCalculatedFromArrangement()
    {
        var schematic = CreateConnectedSchematic();

        Assert.Multiple(() =>
        {
            Assert.That(schematic.GridWidth, Is.EqualTo(3));
            Assert.That(schematic.GridHeight, Is.EqualTo(3));
            Assert.That(schematic.Components, Has.Count.EqualTo(3));
            Assert.That(schematic.Connections, Has.Count.EqualTo(2));
            Assert.That(schematic.OutputDescription, Does.Contain("Produces atoms"));
            Assert.That(schematic.ComponentCost, Is.EqualTo(
                SchematicAnalyzer.CalculateComponentCost(schematic.Components)));
            Assert.That(schematic.ComponentCost, Is.GreaterThan(0));
            Assert.That(schematic.SchematicPrice, Is.EqualTo(250));
            Assert.That(schematic.SellerId, Is.EqualTo("seller-1"));
        });
    }

    [Test]
    public void Schematic_InvalidConnector_ThrowsBeforeItCanBeListed()
    {
        var components = new[]
        {
            new BlueprintComponent(new CoreStabilizer((0, 0)), 0, 0),
            new BlueprintComponent(new MatterContainer((0, 0)), 1, 0)
        };
        var invalid = new[]
        {
            new BlueprintConnector(0, 0, PortSide.Right, 1, 0, PortSide.Left)
        };

        Assert.Throws<ArgumentException>(() => new Schematic(
            "Bad", components, invalid, "seller-1", 10));
    }

    [Test]
    public void Schematic_NegativeOffset_Throws()
    {
        var components = new[] { new BlueprintComponent(new ElectronEmitter((0, 0)), -1, 0) };

        Assert.Throws<ArgumentException>(() => new Schematic(
            "Bad", components, Array.Empty<BlueprintConnector>(), "seller-1", 10));
    }

    [Test]
    public void Schematic_NegativePrice_Throws()
    {
        var components = new[] { new BlueprintComponent(new ElectronEmitter((0, 0)), 0, 0) };

        Assert.Throws<ArgumentOutOfRangeException>(() => new Schematic(
            "Bad", components, Array.Empty<BlueprintConnector>(), "seller-1", -1));
    }

    [Test]
    public void SchematicAnalyzer_ExactNucleusFilter_ProducesAtomRequirement()
    {
        var components = new[]
        {
            new BlueprintComponent(new NucleusFilterComponent((0, 0)) { Mode = "exact", Value = 7 }, 0, 0),
            new BlueprintComponent(new NucleusFilterComponent((0, 0)) { Mode = "exact", Value = 7 }, 1, 0)
        };

        var analysis = SchematicAnalyzer.Analyze(components, Array.Empty<BlueprintConnector>());

        Assert.That(analysis.InputRequirements, Has.Count.EqualTo(1));
        Assert.That(analysis.InputRequirements[0].NucleusNumber, Is.EqualTo(7));
        Assert.That(analysis.InputRequirements[0].Count, Is.EqualTo(2));
        Assert.That(analysis.InputRequirements[0].Display, Is.EqualTo("2x 7(0,0,0,0)"));
    }

    [Test]
    public void SchematicAnalyzer_SelfContainedProduction_RequiresNoExternalAtoms()
    {
        var schematic = CreateConnectedSchematic();

        Assert.That(schematic.InputRequirements, Is.Empty);
    }

    [Test]
    public void SchematicAnalyzer_EmitterLevel_IncreasesComponentCost()
    {
        var levelOne = new ElectronEmitter((0, 0));
        var levelThree = new ElectronEmitter((0, 0));
        levelThree.Upgrade();
        levelThree.Upgrade();

        var cheap = CreateConnectedSchematic(levelOne);
        var expensive = CreateConnectedSchematic(levelThree);

        Assert.That(expensive.ComponentCost, Is.EqualTo(cheap.ComponentCost + 200));
    }

    [Test]
    public void SchematicSerializer_RoundTrip_PreservesIdentityConfigurationAndPrice()
    {
        var emitter = new ElectronEmitter((0, 0));
        emitter.Upgrade();
        emitter.Upgrade();
        var original = CreateConnectedSchematic(emitter);
        var data = SchematicSerializer.Capture(original);

        var restored = SchematicSerializer.Restore(data);

        Assert.Multiple(() =>
        {
            Assert.That(restored.Id, Is.EqualTo("schematic-1"));
            Assert.That(restored.Name, Is.EqualTo("Atom line"));
            Assert.That(restored.SellerId, Is.EqualTo("seller-1"));
            Assert.That(restored.SchematicPrice, Is.EqualTo(250));
            Assert.That(restored.ListedAt, Is.EqualTo(original.ListedAt));
            Assert.That(restored.Components, Has.Count.EqualTo(3));
            Assert.That(restored.Connections, Has.Count.EqualTo(2));
            Assert.That(((ElectronEmitter)restored.Components[0].Template).UpgradeLevel, Is.EqualTo(3));
            Assert.That(restored.ComponentCost, Is.EqualTo(original.ComponentCost));
        });
    }

    [Test]
    public void SchematicFileStore_RoundTrip_PreservesListingsAndPendingEarnings()
    {
        var path = Path.Combine(Path.GetTempPath(), $"elemental-market-{Guid.NewGuid():N}.json");
        try
        {
            var schematic = CreateConnectedSchematic();
            var saved = SchematicFileStore.Save(
                new[] { schematic },
                new System.Collections.Generic.Dictionary<string, double> { ["seller-1"] = 123.5 },
                path);

            var loaded = SchematicFileStore.Load(path, out var pending);

            Assert.That(saved, Is.True);
            Assert.That(loaded, Has.Count.EqualTo(1));
            Assert.That(loaded[0].Id, Is.EqualTo("schematic-1"));
            Assert.That(loaded[0].Name, Is.EqualTo("Atom line"));
            Assert.That(pending["seller-1"], Is.EqualTo(123.5));
        }
        finally
        {
            if (File.Exists(path)) File.Delete(path);
        }
    }

    [Test]
    public void TechTree_SchematixNode_RequiresBasicUnlocksAndCanBePurchased()
    {
        var tree = new TechTree { Money = 1000 };
        var node = tree.GetNode(TechTree.SchematixId)!;

        Assert.That(node.IsUnlocked, Is.False);
        Assert.That(tree.PurchaseNode(TechTree.SchematixId), Is.False);

        tree.GetNode("ee_unlock")!.IsPurchased = true;
        tree.GetNode("cs_unlock")!.IsPurchased = true;
        Assert.That(tree.UnlockNode(TechTree.SchematixId), Is.True);
        Assert.That(tree.PurchaseNode(TechTree.SchematixId), Is.True);
        Assert.That(tree.GetNode(TechTree.SchematixId)!.IsPurchased, Is.True);
    }

    [Test]
    public void SchematicFileStore_LoadSkipsMalformedListingsIndividually()
    {
        var path = Path.Combine(Path.GetTempPath(), $"elemental-market-{Guid.NewGuid():N}.json");
        try
        {
            var valid = CreateConnectedSchematic();
            var invalidData = SchematicSerializer.Capture(valid);
            invalidData.Id = "bad";
            invalidData.Name = "Bad";
            invalidData.Components[0].TypeId = "NOPE";
            var payload = new
            {
                version = 1,
                schematics = new[] { invalidData, SchematicSerializer.Capture(valid) },
                pendingEarnings = new Dictionary<string, double>()
            };
            File.WriteAllText(path, JsonSerializer.Serialize(payload, new JsonSerializerOptions
            {
                PropertyNamingPolicy = JsonNamingPolicy.CamelCase
            }));

            var loaded = SchematicFileStore.Load(path, out var pending);

            Assert.Multiple(() =>
            {
                Assert.That(loaded, Has.Count.EqualTo(1));
                Assert.That(loaded[0].Id, Is.EqualTo(valid.Id));
                Assert.That(pending, Is.Empty);
            });
        }
        finally
        {
            if (File.Exists(path)) File.Delete(path);
        }
    }
}
