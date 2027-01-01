// File: Atlas.cs
// Purpose: Infinite exploration atlas with rarity tiers, hidden prizes, reveal and explore rules.
// Spec: Section 6.2 - Exploration
// Part of: Elemental Synthesis - Game Specification

using System;
using System.Collections.Generic;
using System.Linq;

namespace ElementalSynthesis.Core;

/// <summary>
/// Rarity of an atlas node. Rarer nodes hold bigger prizes.
/// </summary>
public enum AtlasRarity
{
    /// <summary>Common node.</summary>
    Normal,

    /// <summary>Rare node, on nodes whose coordinates are both multiples of 5.</summary>
    Rare,

    /// <summary>Epic node, on nodes whose coordinates are both multiples of 10.</summary>
    Epic,

    /// <summary>Legendary node, on nodes whose coordinates are both multiples of 50.</summary>
    Legendary,

    /// <summary>Mythic node, on nodes whose coordinates are both multiples of 100.</summary>
    Mythic
}

/// <summary>
/// Kind of prize hidden in an atlas node. Special is reserved for a future
/// system; every other kind is granted when the node is explored.
/// </summary>
public enum AtlasPrizeType
{
    /// <summary>Money added to the player's balance.</summary>
    Money,

    /// <summary>A concrete power-up item added to the player's owned power-ups.</summary>
    PowerUp,

    /// <summary>A free level in an eligible repeatable tech node.</summary>
    Upgrade,

    /// <summary>A compound delivered inside a Matter Container.</summary>
    Compound,

    /// <summary>A special prize (reserved for later).</summary>
    Special,

    /// <summary>A random component instance added to the inventory.</summary>
    Component
}

/// <summary>
/// A prize stored in an atlas node. The prize is generated when the node is
/// revealed and is only shown to the player after the node is explored.
/// </summary>
public sealed class AtlasPrize
{
    /// <summary>The kind of prize.</summary>
    public AtlasPrizeType Type { get; set; }

    /// <summary>Money granted by a <see cref="AtlasPrizeType.Money"/> prize.</summary>
    public double Money { get; set; }

    /// <summary>
    /// Concrete payload for non-money prizes: encoded power-up item, tech node
    /// id, formal compound notation, or component catalog type id.
    /// </summary>
    public string Detail { get; set; } = string.Empty;

    /// <summary>Human-readable description shown after the node is explored.</summary>
    public string Describe() => Type switch
    {
        AtlasPrizeType.Money => $"{Money:F0} money",
        AtlasPrizeType.PowerUp => PowerUpPayloads.TryDecodeDetail(Detail, out var item)
            ? $"Power-up: {item.DisplayName}"
            : "Power-up",
        AtlasPrizeType.Upgrade => Atlas.GetUpgradeNodeName(Detail) is { } upgradeName
            ? $"Tech upgrade: {upgradeName}"
            : string.IsNullOrWhiteSpace(Detail) ? "Tech upgrade" : $"Tech upgrade: {Detail}",
        AtlasPrizeType.Compound => TryDecodeCompound(out var compound) && compound is not null
            ? DescribeCompound(compound)
            : "Compound",
        AtlasPrizeType.Component => DescribeComponent(Detail),
        AtlasPrizeType.Special => "Special prize (coming soon)",
        _ => "Unknown prize"
    };

    /// <summary>Decodes the compound stored in a <see cref="AtlasPrizeType.Compound"/> detail.</summary>
    /// <param name="compound">The decoded compound, or null when the detail is invalid.</param>
    /// <returns>true when the detail contains a valid compound.</returns>
    public bool TryDecodeCompound(out Compound? compound)
    {
        compound = null;
        if (Type != AtlasPrizeType.Compound) return false;

        var parsed = CompoundFormalNotation.TryParse(Detail);
        if (!parsed.Success || parsed.Compound is null) return false;
        compound = parsed.Compound;
        return true;
    }

    private static string DescribeCompound(Compound compound)
    {
        var atomCount = compound.Atoms.Count;
        var bondCount = compound.Bonds.Count;
        return $"Compound: {atomCount} atom{(atomCount == 1 ? string.Empty : "s")}, " +
            $"{bondCount} bond{(bondCount == 1 ? string.Empty : "s")}";
    }

    private static string DescribeComponent(string detail) =>
        !string.IsNullOrWhiteSpace(detail) && ComponentCatalog.Find(detail) is { } entry
            ? $"Component: {entry.Name}"
            : "Component";
}

/// <summary>
/// One node of the atlas. A node is either hidden (not in the atlas at all),
/// revealed (visible, prize not taken) or explored (visited, prize taken).
/// </summary>
public sealed class AtlasNode
{
    /// <summary>Creates a node at a coordinate.</summary>
    public AtlasNode(int x, int y)
    {
        X = x;
        Y = y;
    }

    /// <summary>Grid X coordinate.</summary>
    public int X { get; }

    /// <summary>Grid Y coordinate.</summary>
    public int Y { get; }

    /// <summary>Rarity, fixed on special coordinates and rolled elsewhere.</summary>
    public AtlasRarity Rarity { get; set; }

    /// <summary>The prize, or null for the origin.</summary>
    public AtlasPrize? Prize { get; set; }

    /// <summary>Whether the player can see this node.</summary>
    public bool IsRevealed { get; set; }

    /// <summary>Whether the player has visited this node and taken its prize.</summary>
    public bool IsExplored { get; set; }

    /// <summary>Whether this node is the starting point.</summary>
    public bool IsOrigin => X == 0 && Y == 0;
}

/// <summary>
/// The player's atlas: an infinite grid of nodes starting at the origin.
/// The origin is explored and every node within <see cref="RevealRadius"/>
/// (Manhattan distance) of an explored node is revealed. A node can be
/// explored when it is revealed, not yet explored, and orthogonally adjacent
/// to an explored node; exploring costs money that grows with the distance
/// from the origin.
/// </summary>
public sealed class Atlas
{
    /// <summary>Manhattan radius revealed around every explored node.</summary>
    public const int RevealRadius = 4;

    /// <summary>Money charged per unit of Manhattan distance when exploring.</summary>
    public const double CostPerDistance = 100;

    /// <summary>Repeatable tech node ids eligible for an upgrade prize.</summary>
    public static IReadOnlyList<string> UpgradeNodeIds { get; } = Array.AsReadOnly(new[]
    {
        "nucleus_enhancer",
        "ef_time_reduction",
        "nf_time_reduction",
        "cf_time_reduction",
        "aa_time_reduction",
        "ac_time_reduction",
        "ce_success",
        "container_capacity"
    });

    private readonly Dictionary<(int X, int Y), AtlasNode> _nodes = new();
    private readonly Random _random;

    /// <summary>
    /// Creates an atlas with the origin explored and its surroundings revealed.
    /// </summary>
    /// <param name="seed">Optional random seed for deterministic prizes (tests).</param>
    public Atlas(int? seed = null)
    {
        _random = seed.HasValue ? new Random(seed.Value) : new Random();
        Reset();
    }

    /// <summary>Every node currently known to the player (revealed or explored).</summary>
    public IReadOnlyCollection<AtlasNode> Nodes => _nodes.Values;

    /// <summary>Number of nodes the player can see.</summary>
    public int RevealedCount => _nodes.Values.Count(node => node.IsRevealed);

    /// <summary>Number of nodes the player has explored.</summary>
    public int ExploredCount => _nodes.Values.Count(node => node.IsExplored);

    /// <summary>Manhattan distance from the origin.</summary>
    public int GetDistance(int x, int y) => Math.Abs(x) + Math.Abs(y);

    /// <summary>Money required to explore a node: 100 per unit of Manhattan distance.</summary>
    public double GetExploreCost(int x, int y) => CostPerDistance * GetDistance(x, y);

    /// <summary>Gets a known node, or null when the node has not been revealed.</summary>
    public AtlasNode? GetNode(int x, int y) =>
        _nodes.TryGetValue((x, y), out var node) ? node : null;

    /// <summary>Whether a node has been revealed.</summary>
    public bool IsRevealed(int x, int y) => GetNode(x, y)?.IsRevealed == true;

    /// <summary>Whether a node has been explored.</summary>
    public bool IsExplored(int x, int y) => GetNode(x, y)?.IsExplored == true;

    /// <summary>
    /// Whether a node orthogonally touches an explored node.
    /// </summary>
    public bool IsAdjacentToExplored(int x, int y) =>
        IsExplored(x - 1, y) || IsExplored(x + 1, y) ||
        IsExplored(x, y - 1) || IsExplored(x, y + 1);

    /// <summary>
    /// Whether a node can be explored right now (ignoring money).
    /// </summary>
    /// <param name="x">Node X.</param>
    /// <param name="y">Node Y.</param>
    /// <param name="error">Reason it cannot be explored, or null.</param>
    public bool CanExplore(int x, int y, out string? error)
    {
        error = null;

        if (GetNode(x, y) is not { IsRevealed: true })
        {
            error = $"Node ({x}, {y}) has not been revealed yet.";
            return false;
        }

        if (IsExplored(x, y))
        {
            error = $"Node ({x}, {y}) has already been explored.";
            return false;
        }

        if (!IsAdjacentToExplored(x, y))
        {
            error = $"Node ({x}, {y}) must be adjacent to an explored node.";
            return false;
        }

        return true;
    }

    /// <summary>
    /// Marks a node explored and reveals the radius around it. Call
    /// <see cref="CanExplore"/> first; this throws when the node is not explorable.
    /// </summary>
    /// <returns>The explored node, including its claimed prize.</returns>
    public AtlasNode Explore(int x, int y)
    {
        if (!CanExplore(x, y, out var error))
        {
            throw new InvalidOperationException(error);
        }

        var node = _nodes[(x, y)];
        node.IsExplored = true;
        node.IsRevealed = true;
        RevealAround(x, y);
        return node;
    }

    /// <summary>
    /// Clears the atlas back to a fresh game: origin explored, surroundings revealed.
    /// </summary>
    public void Reset()
    {
        _nodes.Clear();
        _nodes[(0, 0)] = new AtlasNode(0, 0)
        {
            Rarity = AtlasRarity.Normal,
            IsRevealed = true,
            IsExplored = true
        };
        RevealAround(0, 0);
    }

    /// <summary>
    /// Whether a coordinate has a fixed rarity because both coordinates are
    /// multiples of 5 (rare), 10 (epic), 50 (legendary) or 100 (mythic).
    /// </summary>
    public static bool HasFixedRarity(int x, int y, out AtlasRarity rarity)
    {
        if (x % 100 == 0 && y % 100 == 0)
        {
            rarity = AtlasRarity.Mythic;
            return true;
        }

        if (x % 50 == 0 && y % 50 == 0)
        {
            rarity = AtlasRarity.Legendary;
            return true;
        }

        if (x % 10 == 0 && y % 10 == 0)
        {
            rarity = AtlasRarity.Epic;
            return true;
        }

        if (x % 5 == 0 && y % 5 == 0)
        {
            rarity = AtlasRarity.Rare;
            return true;
        }

        rarity = AtlasRarity.Normal;
        return false;
    }

    /// <summary>
    /// Maps a uniform roll in [0, 100) to a rolled rarity:
    /// 1 mythic, 4 legendary, 15 epic, 30 rare, 50 normal.
    /// </summary>
    public static AtlasRarity RollRarity(int roll)
    {
        if (roll is < 0 or >= 100)
        {
            throw new ArgumentOutOfRangeException(nameof(roll), roll, "The roll must be in [0, 100).");
        }

        if (roll < 1) return AtlasRarity.Mythic;
        if (roll < 5) return AtlasRarity.Legendary;
        if (roll < 20) return AtlasRarity.Epic;
        if (roll < 50) return AtlasRarity.Rare;
        return AtlasRarity.Normal;
    }

    /// <summary>
    /// Gets the display name for a repeatable tech node id used by upgrade prizes.
    /// </summary>
    /// <param name="nodeId">Upgrade prize detail value.</param>
    /// <returns>The player-facing node name, or null when the id is not an upgrade target.</returns>
    public static string? GetUpgradeNodeName(string? nodeId) => nodeId switch
    {
        "nucleus_enhancer" => "Nucleus Enhancer",
        "ef_time_reduction" => "EF Time Reduction",
        "nf_time_reduction" => "NF Time Reduction",
        "cf_time_reduction" => "Compound Filter Time Reduction",
        "aa_time_reduction" => "AA Time Reduction",
        "ac_time_reduction" => "AC Time Reduction",
        "ce_success" => "CE Success Chance",
        "container_capacity" => "Container Capacity",
        _ => null
    };

    /// <summary>
    /// Money range for a money prize of each rarity. Rarer nodes pay more.
    /// </summary>
    public static (double Min, double Max) GetMoneyRange(AtlasRarity rarity) => rarity switch
    {
        AtlasRarity.Normal => (25, 100),
        AtlasRarity.Rare => (150, 500),
        AtlasRarity.Epic => (800, 2500),
        AtlasRarity.Legendary => (5000, 15000),
        AtlasRarity.Mythic => (30000, 100000),
        _ => (0, 0)
    };

    /// <summary>
    /// Rolls a random compound for a compound prize. Rarer nodes yield larger
    /// connected compounds: Epic has 2 atoms, Legendary 2-3 and Mythic 3-4.
    /// </summary>
    /// <param name="rarity">Node rarity controlling the compound size.</param>
    /// <param name="rng">Random source used for size, shape, atoms and bonds.</param>
    /// <returns>A valid connected compound.</returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="rng"/> is null.</exception>
    public static Compound CreateRandomCompound(AtlasRarity rarity, Random rng)
    {
        ArgumentNullException.ThrowIfNull(rng);

        var atomCount = rarity switch
        {
            AtlasRarity.Epic => 2,
            AtlasRarity.Legendary => rng.Next(2, 4),
            AtlasRarity.Mythic => rng.Next(3, 5),
            _ => 2
        };

        var positions = new List<(int X, int Y)> { (0, 0) };
        var edges = new List<((int X, int Y) From, (int X, int Y) To, int Strength)>();
        var directions = new[] { (X: 1, Y: 0), (X: -1, Y: 0), (X: 0, Y: 1), (X: 0, Y: -1) };

        while (positions.Count < atomCount)
        {
            var candidates = new List<((int X, int Y) Parent, (int X, int Y) Position)>();
            foreach (var position in positions)
            {
                foreach (var direction in directions)
                {
                    var neighbor = (position.X + direction.X, position.Y + direction.Y);
                    if (!positions.Contains(neighbor))
                        candidates.Add((position, neighbor));
                }
            }

            var choice = candidates[rng.Next(candidates.Count)];
            positions.Add(choice.Position);
            edges.Add((choice.Parent, choice.Position, rng.Next(1, 5)));
        }

        var sides = new Dictionary<(int X, int Y), int[]>();
        foreach (var position in positions)
        {
            var electronSides = new int[4];
            for (var side = 0; side < electronSides.Length; side++)
                electronSides[side] = rng.Next(0, 5);
            sides[position] = electronSides;
        }

        foreach (var edge in edges)
        {
            var fromSide = SideIndexForStep(edge.To.X - edge.From.X, edge.To.Y - edge.From.Y);
            var toSide = SideIndexForStep(edge.From.X - edge.To.X, edge.From.Y - edge.To.Y);
            sides[edge.From][fromSide] = edge.Strength;
            sides[edge.To][toSide] = edge.Strength;
        }

        var compound = new Compound("*");
        foreach (var position in positions)
        {
            var electronSides = sides[position];
            var atom = new Atom(
                electronSides[0], electronSides[1], electronSides[2], electronSides[3],
                rng.Next(1, 100));
            compound.Atoms.Add(new PositionedAtom(atom, position.X, position.Y));
        }

        foreach (var edge in edges)
            compound.Bonds.Add(new CompoundBond(edge.From, edge.To, edge.Strength));

        compound.Normalize();
        return compound;
    }

    private static int SideIndexForStep(int dx, int dy) => (dx, dy) switch
    {
        (0, 1) => 0,  // Top
        (1, 0) => 1,  // Right
        (0, -1) => 2, // Bottom
        (-1, 0) => 3, // Left
        _ => 0
    };

    /// <summary>
    /// Captures every known node for saving.
    /// </summary>
    public GameSaveData.AtlasData CaptureData() => new()
    {
        Nodes = _nodes.Values
            .OrderBy(node => node.Y)
            .ThenBy(node => node.X)
            .Select(node => new GameSaveData.AtlasNodeData
            {
                X = node.X,
                Y = node.Y,
                Rarity = (int)node.Rarity,
                IsRevealed = node.IsRevealed,
                IsExplored = node.IsExplored,
                PrizeType = node.Prize is null ? -1 : (int)node.Prize.Type,
                PrizeMoney = node.Prize?.Money ?? 0,
                PrizeDetail = node.Prize?.Detail ?? string.Empty
            })
            .ToList()
    };

    /// <summary>
    /// Restores a saved atlas. Invalid entries are skipped, the origin is always
    /// explored, and missing reveals around explored nodes are repaired. An empty
    /// or null snapshot (old save) produces a fresh atlas.
    /// </summary>
    public void Restore(GameSaveData.AtlasData? data)
    {
        _nodes.Clear();

        foreach (var saved in data?.Nodes ?? new List<GameSaveData.AtlasNodeData>())
        {
            if (_nodes.ContainsKey((saved.X, saved.Y))) continue;
            if (!Enum.IsDefined(typeof(AtlasRarity), saved.Rarity)) continue;

            var node = new AtlasNode(saved.X, saved.Y)
            {
                Rarity = (AtlasRarity)saved.Rarity,
                IsRevealed = saved.IsRevealed || saved.IsExplored,
                IsExplored = saved.IsExplored
            };

            if (saved.PrizeType >= 0 && Enum.IsDefined(typeof(AtlasPrizeType), saved.PrizeType))
            {
                node.Prize = new AtlasPrize
                {
                    Type = (AtlasPrizeType)saved.PrizeType,
                    Money = saved.PrizeMoney,
                    Detail = saved.PrizeDetail ?? string.Empty
                };
            }

            _nodes[(saved.X, saved.Y)] = node;
        }

        if (!_nodes.TryGetValue((0, 0), out var origin))
        {
            origin = new AtlasNode(0, 0) { Rarity = AtlasRarity.Normal };
            _nodes[(0, 0)] = origin;
        }

        origin.IsRevealed = true;
        origin.IsExplored = true;
        origin.Prize = null;

        foreach (var explored in _nodes.Values.Where(node => node.IsExplored).ToList())
        {
            RevealAround(explored.X, explored.Y);
        }
    }

    private void RevealAround(int centerX, int centerY)
    {
        for (var dx = -RevealRadius; dx <= RevealRadius; dx++)
        {
            var maxDy = RevealRadius - Math.Abs(dx);
            for (var dy = -maxDy; dy <= maxDy; dy++)
            {
                var x = centerX + dx;
                var y = centerY + dy;
                if (_nodes.ContainsKey((x, y))) continue;

                var rarity = HasFixedRarity(x, y, out var fixedRarity)
                    ? fixedRarity
                    : RollRarity(_random.Next(100));
                _nodes[(x, y)] = new AtlasNode(x, y)
                {
                    Rarity = rarity,
                    Prize = RollPrize(rarity),
                    IsRevealed = true
                };
            }
        }
    }

    private AtlasPrize RollPrize(AtlasRarity rarity)
    {
        var typeRoll = _random.Next(100);
        var type = rarity switch
        {
            AtlasRarity.Normal => AtlasPrizeType.Money,
            AtlasRarity.Rare => typeRoll < 85 ? AtlasPrizeType.Money
                : typeRoll < 95 ? AtlasPrizeType.Upgrade
                : AtlasPrizeType.Component,
            AtlasRarity.Epic => typeRoll < 75 ? AtlasPrizeType.Money
                : typeRoll < 85 ? AtlasPrizeType.Upgrade
                : typeRoll < 95 ? AtlasPrizeType.Compound
                : AtlasPrizeType.Component,
            AtlasRarity.Legendary => typeRoll < 65 ? AtlasPrizeType.Money
                : typeRoll < 80 ? AtlasPrizeType.Compound
                : typeRoll < 90 ? AtlasPrizeType.PowerUp
                : typeRoll < 95 ? AtlasPrizeType.Upgrade
                : AtlasPrizeType.Component,
            AtlasRarity.Mythic => typeRoll < 50 ? AtlasPrizeType.Money
                : typeRoll < 70 ? AtlasPrizeType.PowerUp
                : typeRoll < 85 ? AtlasPrizeType.Compound
                : typeRoll < 90 ? AtlasPrizeType.Special
                : typeRoll < 95 ? AtlasPrizeType.Upgrade
                : AtlasPrizeType.Component,
            _ => AtlasPrizeType.Money
        };

        if (type == AtlasPrizeType.PowerUp)
        {
            var definition = PowerUpCatalog.All[_random.Next(PowerUpCatalog.All.Count)];
            var tier = rarity == AtlasRarity.Mythic ? PowerUpTier.Big : PowerUpTier.Small;
            var item = PowerUpFactory.Create(definition.Type, tier, _random);
            return new AtlasPrize
            {
                Type = AtlasPrizeType.PowerUp,
                Detail = PowerUpPayloads.EncodeDetail(item)
            };
        }

        if (type == AtlasPrizeType.Component)
        {
            var entry = ComponentCatalog.All[_random.Next(ComponentCatalog.All.Count)];
            return new AtlasPrize
            {
                Type = AtlasPrizeType.Component,
                Detail = entry.TypeId
            };
        }

        if (type == AtlasPrizeType.Compound)
        {
            var compound = CreateRandomCompound(rarity, _random);
            return new AtlasPrize
            {
                Type = AtlasPrizeType.Compound,
                Detail = CompoundFormalNotation.ToNotation(compound)
            };
        }

        if (type == AtlasPrizeType.Upgrade)
        {
            return new AtlasPrize
            {
                Type = AtlasPrizeType.Upgrade,
                Detail = UpgradeNodeIds[_random.Next(UpgradeNodeIds.Count)]
            };
        }

        if (type != AtlasPrizeType.Money)
        {
            return new AtlasPrize { Type = type };
        }

        var (min, max) = GetMoneyRange(rarity);
        return new AtlasPrize
        {
            Type = AtlasPrizeType.Money,
            Money = Math.Round(min + _random.NextDouble() * (max - min))
        };
    }
}
