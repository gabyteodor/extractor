// File: TechTree.cs
// Purpose: DAG-based tech tree with points + money prerequisites.
// Spec: Section 6 - Tech Tree
// Part of: Elemental Synthesis - Game Specification

using System;
using System.Collections.Generic;
using System.Linq;

namespace ElementalSynthesis.Core;

/// <summary>
/// Represents a node in the tech tree.
/// </summary>
public class TechNode
{
    /// <summary>
    /// The unique identifier for this tech node.
    /// </summary>
    public string Id { get; }

    /// <summary>
    /// The human-readable name of this tech node.
    /// </summary>
    public string Name { get; }

    /// <summary>
    /// The description of this tech node.
    /// </summary>
    public string Description { get; }

    /// <summary>
    /// The cost in atoms to unlock this tech.
    /// </summary>
    public double CostAtoms { get; }

    /// <summary>
    /// The cost in money to unlock this tech.
    /// </summary>
    public double CostMoney { get; }

    /// <summary>
    /// The prerequisite tech node IDs (DAG - can have multiple prerequisites).
    /// </summary>
    public List<string> Prerequisites { get; }

    /// <summary>
    /// Whether this tech node is unlocked.
    /// </summary>
    public bool IsUnlocked { get; set; }

    /// <summary>
    /// Whether this tech node has been purchased.
    /// </summary>
    public bool IsPurchased { get; set; }

    /// <summary>
    /// Whether the node can be purchased repeatedly to increase its level.
    /// </summary>
    public bool IsRepeatable { get; set; }

    /// <summary>
    /// Current upgrade level for repeatable nodes (0 means base/unpurchased).
    /// </summary>
    public int CurrentLevel { get; set; }

    /// <summary>
    /// Maximum CurrentLevel for repeatable nodes (0 means unlimited).
    /// </summary>
    public int MaxLevel { get; set; }

    /// <summary>
    /// Creates a new TechNode.
    /// </summary>
    /// <param "id">The unique identifier.</param>
    /// <param "name">The display name.</param>
    /// <param "description">The description.</param>
    /// <param "costAtoms">The atom cost.</param>
    /// <param "costMoney">The money cost.</param>
    /// <param "prerequisites">The prerequisite node IDs.</param>
    public TechNode(string id, string name, string description, double costAtoms, double costMoney, List<string> prerequisites = null)
    {
        Id = id;
        Name = name;
        Description = description;
        CostAtoms = costAtoms;
        CostMoney = costMoney;
        Prerequisites = prerequisites ?? new List<string>();
        IsUnlocked = false;
        IsPurchased = false;
        IsRepeatable = false;
        CurrentLevel = 0;
    }
}

/// <summary>
/// Tech Tree management system.
/// DAG-based tech tree with points + money prerequisites.
/// Inventory/container upgrades are tech nodes.
/// </summary>
public class TechTree
{
    /// <summary>
    /// Identifier for the container replacement upgrade.
    /// </summary>
    public const string EfficientHandlingId = "efficient_handling";

    /// <summary>
    /// Identifier for the tech node that unlocks the Schematix market.
    /// </summary>
    public const string SchematixId = "schematix_unlock";

    /// <summary>
    /// All tech nodes in the tree.
    /// </summary>
    private Dictionary<string, TechNode> _nodes;

    /// <summary>
    /// The player's current atom count.
    /// </summary>
    public double Atoms { get; set; }

    /// <summary>
    /// The player's current money count.
    /// </summary>
    public double Money { get; set; }

    /// <summary>
    /// Creates a new TechTree with default nodes and the EE/CS root unlocks visible for purchase.
    /// </summary>
    public TechTree()
    {
        _nodes = new Dictionary<string, TechNode>();

        // Initialize default tech nodes
        InitializeDefaultNodes();
    }

    /// <summary>
    /// Initializes the default tech nodes for the game.
    /// </summary>
    private void InitializeDefaultNodes()
    {
        // Tier 1: Basic unlocks
        _nodes["ee_unlock"] = new TechNode(
            "ee_unlock",
            "Electron Emitter Unlock",
            "Unlocks the Electron Emitter component",
            costAtoms: 0,
            costMoney: 50,
            prerequisites: null)
        {
            IsUnlocked = true
        };

        _nodes["cs_unlock"] = new TechNode(
            "cs_unlock",
            "Core Stabilizer Unlock",
            "Unlocks the Core Stabilizer component",
            costAtoms: 0,
            costMoney: 75,
            prerequisites: null)
        {
            IsUnlocked = true
        };

        _nodes["ap_unlock"] = new TechNode(
            "ap_unlock",
            "Atom Producer Unlock",
            "Unlocks the Atom Producer component",
            costAtoms: 0,
            costMoney: 100,
            prerequisites: new List<string> { "ee_unlock", "cs_unlock" });

        // Tier 2: Production upgrades
        _nodes["ee_capacity"] = new TechNode(
            "ee_capacity",
            "EE Production Capacity",
            "Increases EE production rate by 50%",
            costAtoms: 0,
            costMoney: 150,
            prerequisites: new List<string> { "ee_unlock" });

        _nodes["cs_capacity"] = new TechNode(
            "cs_capacity",
            "CS Production Capacity",
            "Increases CS production rate by 50%",
            costAtoms: 0,
            costMoney: 150,
            prerequisites: new List<string> { "cs_unlock" });

        // Tier 3: Advanced components
        _nodes["aa_unlock"] = new TechNode(
            "aa_unlock",
            "Atom Accelerator Unlock",
            "Unlocks the Atom Accelerator component",
            costAtoms: 0,
            costMoney: 200,
            prerequisites: new List<string> { "ap_unlock" });

        _nodes["fz_unlock"] = new TechNode(
            "fz_unlock",
            "Atomic Fuser Unlock",
            "Unlocks the Atomic Fuser component",
            costAtoms: 0,
            costMoney: 250,
            prerequisites: new List<string> { "ap_unlock" });

        // Inventory handling is currently free and available without prerequisites.
        _nodes[EfficientHandlingId] = new TechNode(
            EfficientHandlingId,
            "Efficient Handling",
            "Moving a filled container into inventory replaces it with an empty container, preserving capacity, rotation, and connections.",
            costAtoms: 0,
            costMoney: 0,
            prerequisites: null)
        {
            IsUnlocked = true
        };

        // Nucleus Enhancer: repeatable upgrade that raises the maximum nucleus number
        // a Core Stabilizer can produce. Costs 50 money per new level.
        _nodes["nucleus_enhancer"] = new TechNode(
            "nucleus_enhancer",
            "Nucleus Enhancer",
            "Increases the maximum nucleus number a Core Stabilizer can produce. Starts at level 1 (nucleus #1). Each upgrade costs (10 × current level)² money.",
            costAtoms: 0,
            costMoney: 50,
            prerequisites: null)
        {
            IsUnlocked = true,
            IsRepeatable = true,
            // CurrentLevel counts purchases above the starting nucleus #1,
            // so 98 is the last purchase (maximum nucleus number 99).
            MaxLevel = 98
        };

        // Electron Filter time reduction: repeatable upgrade that reduces EF processing time by 0.03s per level.
        _nodes["ef_time_reduction"] = new TechNode(
            "ef_time_reduction",
            "EF Time Reduction",
            "Reduces Electron Filter processing time by 0.03s per level (max 300).",
            costAtoms: 0,
            costMoney: 50,
            prerequisites: null)
        {
            IsUnlocked = true,
            IsRepeatable = true,
            MaxLevel = FilterTimeReduction.MaximumLevel
        };

        // Nucleus Filter time reduction: repeatable upgrade that reduces NF processing time by 0.03s per level.
        _nodes["nf_time_reduction"] = new TechNode(
            "nf_time_reduction",
            "NF Time Reduction",
            "Reduces Nucleus Filter processing time by 0.03s per level (max 300).",
            costAtoms: 0,
            costMoney: 50,
            prerequisites: null)
        {
            IsUnlocked = true,
            IsRepeatable = true,
            MaxLevel = FilterTimeReduction.MaximumLevel
        };

        // Compound Filter time reduction: repeatable upgrade shared by all compound filters (CNF, CLF, CCF, CBF, CSF, IF).
        _nodes["cf_time_reduction"] = new TechNode(
            "cf_time_reduction",
            "Compound Filter Time Reduction",
            "Reduces Compound Filter processing time by 0.03s per level (max 300).",
            costAtoms: 0,
            costMoney: 50)
        {
            IsUnlocked = true,
            IsRepeatable = true,
            MaxLevel = FilterTimeReduction.MaximumLevel
        };

        // Atom Accelerator time reduction: repeatable upgrade that reduces AA processing time by 0.01s per level.
        _nodes["aa_time_reduction"] = new TechNode(
            "aa_time_reduction",
            "AA Time Reduction",
            "Reduces Atom Accelerator processing time by 0.01s per level (max 99).",
            costAtoms: 0,
            costMoney: 50,
            prerequisites: null)
        {
            IsUnlocked = true,
            IsRepeatable = true,
            MaxLevel = 99
        };

        // Atom Collider time reduction: repeatable upgrade that reduces AC processing time by 0.01s per level.
        _nodes["ac_time_reduction"] = new TechNode(
            "ac_time_reduction",
            "AC Time Reduction",
            "Reduces Atom Collider processing time by 0.01s per level (max 99).",
            costAtoms: 0,
            costMoney: 50)
        {
            IsUnlocked = true,
            IsRepeatable = true,
            MaxLevel = 99
        };

        // Compound Enricher success chance: repeatable upgrade, +1% per level up to 95%.
        _nodes["ce_success"] = new TechNode(
            "ce_success",
            "CE Success Chance",
            "Increases the Compound Enricher success chance by 1% per level (max 45 levels, up to 95%).",
            costAtoms: 0,
            costMoney: 50)
        {
            IsUnlocked = true,
            IsRepeatable = true,
            MaxLevel = CompoundEnricher.MaximumSuccessChanceLevel
        };

        // Container capacity: repeatable upgrade that raises every container's capacity by 10 items per level.
        _nodes["container_capacity"] = new TechNode(
            "container_capacity",
            "Container Capacity",
            "Increases every container's capacity by 10 items per level.",
            costAtoms: 0,
            costMoney: 100,
            prerequisites: null)
        {
            IsUnlocked = true,
            IsRepeatable = true
        };

        // Tier 4: Inventory upgrades
        _nodes["inventory11"] = new TechNode(
            "inventory11",
            "Inventory Expansion (11 slots)",
            "Increases inventory from 10 to 11 slots",
            costAtoms: 0,
            costMoney: 300,
            prerequisites: new List<string> { "ee_unlock", "cs_unlock" });

        _nodes["inventory12"] = new TechNode(
            "inventory12",
            "Inventory Expansion (12 slots)",
            "Increases inventory from 11 to 12 slots",
            costAtoms: 0,
            costMoney: 350,
            prerequisites: new List<string> { "inventory11" });

        // Schematix: unlocks creating and purchasing schematics on the global market.
        _nodes[SchematixId] = new TechNode(
            SchematixId,
            "Schematix Market",
            "Unlocks schematic creation and the global Schematix market.",
            costAtoms: 0,
            costMoney: 500,
            prerequisites: new List<string> { "ee_unlock", "cs_unlock" });

        // Tier 5: Advanced features
        _nodes["cf_unlock"] = new TechNode(
            "cf_unlock",
            "Compound Fuser Unlock",
            "Unlocks the Compound Fuser component",
            costAtoms: 0,
            costMoney: 300,
            prerequisites: new List<string> { "aa_unlock", "fz_unlock" });

        _nodes["enhancer_unlock"] = new TechNode(
            "enhancer_unlock",
            "Enhancer Unlock",
            "Unlocks the Enhancer component",
            costAtoms: 0,
            costMoney: 350,
            prerequisites: new List<string> { "aa_unlock" });
    }

    /// <summary>
    /// Gets a tech node by ID.
    /// </summary>
    /// <param "id">The node ID.</param>
    /// <returns>The TechNode if found, null otherwise.</returns>
    public TechNode GetNode(string id)
    {
        if (_nodes.TryGetValue(id, out var node))
        {
            return node;
        }

        return null;
    }

    /// <summary>
    /// Attempts to purchase a tech node. Repeatable nodes can be purchased multiple times
    /// to increase their level, with the cost scaling by the new level.
    /// </summary>
    /// <param "id">The node ID to purchase.</param>
    /// <returns>true if the purchase was successful; false if requirements not met.</returns>
    public bool PurchaseNode(string id)
    {
        var node = GetNode(id);
        if (node == null) return false;

        // Repeatable nodes can be purchased again to increase their level.
        if (node.IsRepeatable && node.IsPurchased)
        {
            if (node.MaxLevel > 0 && node.CurrentLevel >= node.MaxLevel) return false;

            var newLevel = node.CurrentLevel + 1;
            var (costAtoms, costMoney) = GetNextPurchaseCost(node);

            // Check prerequisites
            foreach (var prereqId in node.Prerequisites)
            {
                var prereqNode = GetNode(prereqId);
                if (prereqNode == null || !prereqNode.IsPurchased)
                {
                    return false; // Prerequisite not met
                }
            }

            // Check atom cost
            if (Atoms < costAtoms)
            {
                return false; // Not enough atoms
            }

            // Check money cost
            if (Money < costMoney)
            {
                return false; // Not enough money
            }

            // Upgrade the level
            Atoms -= costAtoms;
            Money -= costMoney;
            node.CurrentLevel = newLevel;

            // Unlock all dependent nodes
            UnlockDependents(node.Id);

            return true;
        }

        // Check if already purchased (non-repeatable)
        if (node.IsPurchased) return false;

        // Check prerequisites
        foreach (var prereqId in node.Prerequisites)
        {
            var prereqNode = GetNode(prereqId);
            if (prereqNode == null || !prereqNode.IsPurchased)
            {
                return false; // Prerequisite not met
            }
        }

        // Check atom cost
        if (Atoms < node.CostAtoms)
        {
            return false; // Not enough atoms
        }

        // Check money cost
        var firstCostMoney = GetNextPurchaseCost(node).Money;
        if (Money < firstCostMoney)
        {
            return false; // Not enough money
        }

        // Purchase the node
        Atoms -= node.CostAtoms;
        Money -= firstCostMoney;
        node.IsPurchased = true;
        node.IsUnlocked = true;
        node.CurrentLevel = 1;

        // Unlock all dependent nodes (nodes that have this node as a prerequisite)
        UnlockDependents(node.Id);

        return true;
    }

    /// <summary>
    /// Gets the money cost of purchasing a node at the given level.
    /// The Nucleus Enhancer uses (10 × level)²; other nodes use CostMoney × level.
    /// </summary>
    private static double GetPurchaseCost(TechNode node, int level) =>
        node.Id == "nucleus_enhancer"
            ? Math.Pow(10 * level, 2)
            : node.CostMoney * level;

    /// <summary>
    /// Gets the atom and money cost of the next purchase of a node.
    /// Repeatable nodes already purchased cost for their next level;
    /// everything else costs for its first level.
    /// </summary>
    /// <param name="node">The node to price.</param>
    /// <returns>The atom and money cost of the next purchase.</returns>
    public static (double Atoms, double Money) GetNextPurchaseCost(TechNode node)
    {
        ArgumentNullException.ThrowIfNull(node);
        var level = node.IsRepeatable && node.IsPurchased ? node.CurrentLevel + 1 : 1;
        return (node.CostAtoms * level, GetPurchaseCost(node, level));
    }

    /// <summary>
    /// Unlocks every purchased-prerequisite node that is still locked. This
    /// reconciles saves created before a new node was added to the tree.
    /// </summary>
    public void RefreshUnlockedNodes()
    {
        foreach (var node in _nodes.Values)
        {
            if (node.IsPurchased || node.IsUnlocked || node.Prerequisites.Count == 0)
                continue;

            if (node.Prerequisites.All(prereqId =>
                    _nodes.TryGetValue(prereqId, out var prerequisite) && prerequisite.IsPurchased))
            {
                node.IsUnlocked = true;
            }
        }
    }

    /// <summary>
    /// Unlocks all tech nodes that have the specified node as a prerequisite.
    /// </summary>
    /// <param "nodeId">The ID of the node whose dependents to unlock.</param>
    private void UnlockDependents(string nodeId)
    {
        foreach (var kvp in _nodes)
        {
            var node = kvp.Value;
            if (!node.IsPurchased && node.Prerequisites.Contains(nodeId))
            {
                // Check if all prerequisites are now met
                bool allPrereqsMet = node.Prerequisites.All(p => _nodes[p].IsPurchased);
                if (allPrereqsMet)
                {
                    node.IsUnlocked = true;
                    UnlockDependents(node.Id); // Recursively unlock dependents
                }
            }
        }
    }

    /// <summary>
    /// Unlocks a tech node without purchasing (for prerequisite-only unlocking).
    /// </summary>
    /// <param "id">The node ID to unlock.</param>
    /// <returns>true if the node was unlocked successfully.</returns>
    public bool UnlockNode(string id)
    {
        var node = GetNode(id);
        if (node == null) return false;

        // Check prerequisites
        foreach (var prereqId in node.Prerequisites)
        {
            var prereqNode = GetNode(prereqId);
            if (prereqNode == null || !prereqNode.IsPurchased)
            {
                return false; // Prerequisite not met
            }
        }

        node.IsUnlocked = true;
        UnlockDependents(id);
        return true;
    }

    /// <summary>
    /// Grants one free level to a repeatable tech node without charging atoms
    /// or money. Returns false when the node is not repeatable or already at
    /// its maximum level.
    /// </summary>
    /// <param name="id">Tech node identifier.</param>
    /// <param name="upgradedNode">The upgraded node, or null when no level was granted.</param>
    /// <returns>true when a level was granted.</returns>
    public bool TryGrantFreeLevel(string id, out TechNode? upgradedNode)
    {
        upgradedNode = null;
        if (string.IsNullOrWhiteSpace(id)) return false;
        var node = GetNode(id);
        if (node is null || !node.IsRepeatable) return false;
        if (node.MaxLevel > 0 && node.CurrentLevel >= node.MaxLevel) return false;

        node.CurrentLevel++;
        node.IsPurchased = true;
        node.IsUnlocked = true;
        UnlockDependents(node.Id);
        upgradedNode = node;
        return true;
    }

    /// <summary>
    /// Debug helper: unlocks and purchases every tech node without cost.
    /// Repeatable nodes are raised to their maximum level when one is defined;
    /// unlimited nodes are raised to at least level 1.
    /// </summary>
    /// <returns>The number of nodes whose state changed.</returns>
    public int MaxOutAllNodes()
    {
        var changed = 0;
        foreach (var node in _nodes.Values)
        {
            var before = (node.IsPurchased, node.CurrentLevel);
            node.IsUnlocked = true;

            if (node.IsRepeatable)
            {
                var targetLevel = node.MaxLevel > 0 ? node.MaxLevel : Math.Max(1, node.CurrentLevel);
                node.CurrentLevel = Math.Max(node.CurrentLevel, targetLevel);
                node.IsPurchased = true;
            }
            else if (!node.IsPurchased)
            {
                node.IsPurchased = true;
                node.CurrentLevel = 1;
            }

            if (before != (node.IsPurchased, node.CurrentLevel)) changed++;
        }

        return changed;
    }

    /// <summary>
    /// Gets every tech node, for saving and restoring progress.
    /// </summary>
    /// <returns>All tech nodes in the tree.</returns>
    public List<TechNode> GetAllNodes()
    {
        return _nodes.Values.ToList();
    }

    /// <summary>
    /// Gets all unlocked tech nodes.
    /// </summary>
    /// <returns>A list of unlocked tech nodes.</returns>
    public List<TechNode> GetUnlockedNodes()
    {
        return _nodes.Values.Where(n => n.IsUnlocked).ToList();
    }

    /// <summary>
    /// Gets all purchased tech nodes.
    /// </summary>
    /// <returns>A list of purchased tech nodes.</returns>
    public List<TechNode> GetPurchasedNodes()
    {
        return _nodes.Values.Where(n => n.IsPurchased).ToList();
    }

    /// <summary>
    /// Returns a string representation of the tech tree.
    /// </summary>
    /// <returns>String describing the tech tree state.</returns>
    public override string ToString()
    {
        int unlocked = _nodes.Values.Count(n => n.IsUnlocked);
        int purchased = _nodes.Values.Count(n => n.IsPurchased);
        return $"Tech Tree: {purchased}/{_nodes.Count} purchased, {unlocked} unlocked. Atoms: {Atoms}, Money: {Money:F1}";
    }
}