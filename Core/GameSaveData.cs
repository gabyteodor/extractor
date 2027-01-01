// File: GameSaveData.cs
// Purpose: JSON-friendly snapshot of one player's durable game progress.
// Part of: Elemental Synthesis - Game Specification

using System;
using System.Collections.Generic;

namespace ElementalSynthesis.Core;

/// <summary>
/// Durable state of one player's game: money, research atoms, the placed grid,
/// connectors, inventory and tech tree. Runtime buffers (in-flight processing)
/// are not part of the snapshot.
/// </summary>
public sealed class GameSaveData
{
    /// <summary>The save format version written by this build.</summary>
    public const int CurrentVersion = 1;

    /// <summary>The save format version.</summary>
    public int Version { get; set; } = CurrentVersion;

    /// <summary>When the snapshot was taken (UTC).</summary>
    public DateTimeOffset SavedAt { get; set; }

    /// <summary>The player's money balance.</summary>
    public double Money { get; set; }

    /// <summary>The player's research atom count.</summary>
    public double Atoms { get; set; }

    /// <summary>Components placed on the grid.</summary>
    public List<ComponentData> GridComponents { get; set; } = new();

    /// <summary>Connectors between placed components.</summary>
    public List<ConnectorData> Connectors { get; set; } = new();

    /// <summary>Inventory slots, in order; null entries are empty slots.</summary>
    public List<ComponentData?> InventorySlots { get; set; } = new();

    /// <summary>Saved tech tree node state.</summary>
    public List<TechNodeData> TechNodes { get; set; } = new();

    /// <summary>Saved exploration atlas state.</summary>
    public AtlasData Atlas { get; set; } = new();

    /// <summary>Atlas rewards waiting for a free inventory slot.</summary>
    public List<PendingAtlasRewardData> PendingAtlasRewards { get; set; } = new();

    /// <summary>Saved owned/active power-ups and lifetime container-move counter.</summary>
    public PowerUpData PowerUps { get; set; } = new();

    /// <summary>Saved Codex entries (compounds that partially matched the win compound).</summary>
    public CodexData Codex { get; set; } = new();

    /// <summary>Saved unlocked/claimed achievement state. Old saves start empty.</summary>
    public AchievementData Achievements { get; set; } = new();

    /// <summary>Saved stored/active quests. Old saves start with no quests.</summary>
    public QuestData Quests { get; set; } = new();

    /// <summary>
    /// Schematics purchased by the player. Full arrangements are embedded so a
    /// purchased schematic remains usable if the seller later delists it.
    /// </summary>
    public List<SchematicData> OwnedSchematics { get; set; } = new();

    /// <summary>Saved quest inventory. Old saves have no quests.</summary>
    public sealed class QuestData
    {
        /// <summary>Stored and active quests.</summary>
        public List<SavedQuestData> Quests { get; set; } = new();
    }

    /// <summary>One saved quest definition and its active state.</summary>
    public sealed class SavedQuestData
    {
        /// <summary>Stable quest identifier.</summary>
        public Guid Id { get; set; }

        /// <summary>Quest objective type as a <see cref="QuestType"/> value.</summary>
        public int Type { get; set; }

        /// <summary>Objective number (nucleus number, atom count or threshold).</summary>
        public int Number { get; set; }

        /// <summary>Formal notation of the generated target, or empty for atom quests.</summary>
        public string TargetNotation { get; set; } = string.Empty;

        /// <summary>Fixed reward money for compound quests.</summary>
        public double RewardMoney { get; set; }

        /// <summary>Whether the quest is currently active.</summary>
        public bool IsActive { get; set; }
    }

    /// <summary>Saved achievement progress. Old saves have no achievements.</summary>
    public sealed class AchievementData
    {
        /// <summary>Ids of unlocked achievements.</summary>
        public List<string> Unlocked { get; set; } = new();

        /// <summary>Ids of achievements whose rewards have been claimed.</summary>
        public List<string> Claimed { get; set; } = new();

        /// <summary>Progress counters keyed by achievement id.</summary>
        public Dictionary<string, int> Progress { get; set; } = new();
    }

    /// <summary>Saved power-up state. Old saves have none and start empty.</summary>
    public sealed class PowerUpData
    {
        /// <summary>Owned, not-yet-activated power-up items.</summary>
        public List<PowerUpItemData> Owned { get; set; } = new();

        /// <summary>Activated power-up effects.</summary>
        public List<ActivePowerUpData> Active { get; set; } = new();

        /// <summary>Lifetime full-container moves to inventory.</summary>
        public int FullContainerMoves { get; set; }
    }

    /// <summary>One saved owned power-up item.</summary>
    public sealed class PowerUpItemData
    {
        /// <summary>Stable power-up identifier.</summary>
        public string TypeId { get; set; } = string.Empty;

        /// <summary>Tier as a <see cref="PowerUpTier"/> value.</summary>
        public int Tier { get; set; }

        /// <summary>Concrete payload rolled when the item was obtained.</summary>
        public string Payload { get; set; } = string.Empty;
    }

    /// <summary>One saved active power-up effect.</summary>
    public sealed class ActivePowerUpData
    {
        /// <summary>Stable power-up identifier.</summary>
        public string TypeId { get; set; } = string.Empty;

        /// <summary>Tier as a <see cref="PowerUpTier"/> value.</summary>
        public int Tier { get; set; }

        /// <summary>Concrete payload rolled when the item was obtained.</summary>
        public string Payload { get; set; } = string.Empty;

        /// <summary>Remaining seconds for timed effects.</summary>
        public double RemainingSeconds { get; set; }

        /// <summary>Remaining charges for charge-based effects.</summary>
        public int ChargesRemaining { get; set; }

        /// <summary>Target location kind as a <see cref="PowerUpTargetKind"/> value.</summary>
        public int TargetKind { get; set; }

        /// <summary>Target grid X for grid-targeted effects.</summary>
        public int TargetX { get; set; }

        /// <summary>Target grid Y for grid-targeted effects.</summary>
        public int TargetY { get; set; }

        /// <summary>Target inventory slot for stored-targeted effects, or -1.</summary>
        public int TargetSlot { get; set; } = -1;
    }

    /// <summary>Saved Codex entries. Old saves have no codex and start empty.</summary>
    public sealed class CodexData
    {
        /// <summary>Distinct partially matching compounds discovered by the player.</summary>
        public List<CodexEntryData> Entries { get; set; } = new();
    }

    /// <summary>One saved compound in the player's Codex.</summary>
    public sealed class CodexEntryData
    {
        /// <summary>The stored compound matter.</summary>
        public MatterData Compound { get; set; } = new();

        /// <summary>Number of times this compound has been found.</summary>
        public int FoundCount { get; set; } = 1;
    }

    /// <summary>Saved atlas nodes. Old saves have no atlas and start fresh.</summary>
    public sealed class AtlasData
    {
        /// <summary>Every node known to the player (revealed or explored).</summary>
        public List<AtlasNodeData> Nodes { get; set; } = new();
    }

    /// <summary>One saved atlas reward that is waiting for an inventory slot.</summary>
    public sealed class PendingAtlasRewardData
    {
        /// <summary>Prize kind as an <see cref="AtlasPrizeType"/> value.</summary>
        public int Type { get; set; }

        /// <summary>Money granted by a money prize.</summary>
        public double Money { get; set; }

        /// <summary>Concrete payload for component or compound prizes.</summary>
        public string Detail { get; set; } = string.Empty;
    }

    /// <summary>One saved atlas node, its rarity and its (possibly claimed) prize.</summary>
    public sealed class AtlasNodeData
    {
        /// <summary>Node X coordinate.</summary>
        public int X { get; set; }

        /// <summary>Node Y coordinate.</summary>
        public int Y { get; set; }

        /// <summary>Rarity as an <see cref="AtlasRarity"/> value.</summary>
        public int Rarity { get; set; }

        /// <summary>Whether the node is visible to the player.</summary>
        public bool IsRevealed { get; set; }

        /// <summary>Whether the node has been visited and its prize taken.</summary>
        public bool IsExplored { get; set; }

        /// <summary>Prize kind as an <see cref="AtlasPrizeType"/> value, or -1 for no prize.</summary>
        public int PrizeType { get; set; } = -1;

        /// <summary>Money granted by a money prize.</summary>
        public double PrizeMoney { get; set; }

        /// <summary>Concrete payload for non-money prizes.</summary>
        public string PrizeDetail { get; set; } = string.Empty;
    }

    /// <summary>One saved component and its configuration.</summary>
    public sealed class ComponentData
    {
        /// <summary>Catalog type id (for example "EE" or "CON").</summary>
        public string TypeId { get; set; } = string.Empty;

        /// <summary>Grid X position.</summary>
        public int X { get; set; }

        /// <summary>Grid Y position.</summary>
        public int Y { get; set; }

        /// <summary>Rotation in degrees.</summary>
        public int Rotation { get; set; }

        /// <summary>Component tier.</summary>
        public int Tier { get; set; }

        /// <summary>Maximum number of connectors.</summary>
        public int MaxConnectors { get; set; }

        /// <summary>Input port counts per side.</summary>
        public PortData Inputs { get; set; } = new();

        /// <summary>Output port counts per side.</summary>
        public PortData Outputs { get; set; } = new();

        /// <summary>Whether the player locked the component.</summary>
        public bool IsLocked { get; set; }

        /// <summary>Money paid for the component; selling refunds this amount.</summary>
        public double PurchasePrice { get; set; }

        /// <summary>Electron Emitter upgrade level.</summary>
        public int UpgradeLevel { get; set; } = 1;

        /// <summary>Core Stabilizer element (nucleus number) produced.</summary>
        public int ElementType { get; set; } = 1;

        /// <summary>Core Stabilizer output side as a <see cref="PortSide"/> value.</summary>
        public int OutputSide { get; set; }

        /// <summary>Global time-reduction level applied to timed components.</summary>
        public int TimeReductionLevel { get; set; }

        /// <summary>Filter condition mode (any/exact/less/more).</summary>
        public string Mode { get; set; } = "any";

        /// <summary>Filter condition value.</summary>
        public int Value { get; set; }

        /// <summary>Compound Shape Filter drawn skeleton ("x,y>x,y:s" links separated by ';').</summary>
        public string Skeleton { get; set; } = string.Empty;

        /// <summary>Electron Filter top-side mode.</summary>
        public string TopMode { get; set; } = "any";

        /// <summary>Electron Filter right-side mode.</summary>
        public string RightMode { get; set; } = "any";

        /// <summary>Electron Filter bottom-side mode.</summary>
        public string BottomMode { get; set; } = "any";

        /// <summary>Electron Filter left-side mode.</summary>
        public string LeftMode { get; set; } = "any";

        /// <summary>Electron Filter top-side value.</summary>
        public int TopValue { get; set; }

        /// <summary>Electron Filter right-side value.</summary>
        public int RightValue { get; set; }

        /// <summary>Electron Filter bottom-side value.</summary>
        public int BottomValue { get; set; }

        /// <summary>Electron Filter left-side value.</summary>
        public int LeftValue { get; set; }

        /// <summary>Rotator direction (clockwise/counterclockwise).</summary>
        public string Direction { get; set; } = "clockwise";

        /// <summary>Matter Container capacity.</summary>
        public int Capacity { get; set; } = 50;

        /// <summary>Matter Container contents, oldest first.</summary>
        public List<MatterData> Items { get; set; } = new();

        /// <summary>Matter Container alarm configurations and latched states.</summary>
        public List<ContainerAlarmData> Alarms { get; set; } = new();
    }

    /// <summary>Saved state of one container alarm add-on.</summary>
    public sealed class ContainerAlarmData
    {
        /// <summary>Stable alarm identity.</summary>
        public Guid Id { get; set; }

        /// <summary>Condition as a <see cref="ContainerAlarmCondition"/> value.</summary>
        public int Condition { get; set; }

        /// <summary>Threshold for Count &gt; x.</summary>
        public int Threshold { get; set; }

        /// <summary>Whether the alarm has a latched notification.</summary>
        public bool IsTriggered { get; set; }
    }

    /// <summary>Per-side port counts.</summary>
    public sealed class PortData
    {
        /// <summary>Ports on the top side.</summary>
        public int Top { get; set; }

        /// <summary>Ports on the right side.</summary>
        public int Right { get; set; }

        /// <summary>Ports on the bottom side.</summary>
        public int Bottom { get; set; }

        /// <summary>Ports on the left side.</summary>
        public int Left { get; set; }
    }

    /// <summary>A stored atom or compound.</summary>
    public sealed class MatterData
    {
        /// <summary>Formal notation of the matter.</summary>
        public string Notation { get; set; } = "*";

        /// <summary>Atoms and their compound-local positions.</summary>
        public List<AtomData> Atoms { get; set; } = new();

        /// <summary>Bonds between atoms.</summary>
        public List<BondData> Bonds { get; set; } = new();
    }

    /// <summary>One atom inside a compound.</summary>
    public sealed class AtomData
    {
        /// <summary>Compound-local X position.</summary>
        public int X { get; set; }

        /// <summary>Compound-local Y position.</summary>
        public int Y { get; set; }

        /// <summary>Nucleus number.</summary>
        public int NucleusNumber { get; set; }

        /// <summary>Electrons on the top side.</summary>
        public int Top { get; set; }

        /// <summary>Electrons on the right side.</summary>
        public int Right { get; set; }

        /// <summary>Electrons on the bottom side.</summary>
        public int Bottom { get; set; }

        /// <summary>Electrons on the left side.</summary>
        public int Left { get; set; }
    }

    /// <summary>One bond between two atoms.</summary>
    public sealed class BondData
    {
        /// <summary>X of the first atom.</summary>
        public int FromX { get; set; }

        /// <summary>Y of the first atom.</summary>
        public int FromY { get; set; }

        /// <summary>X of the second atom.</summary>
        public int ToX { get; set; }

        /// <summary>Y of the second atom.</summary>
        public int ToY { get; set; }

        /// <summary>Bond strength.</summary>
        public int Strength { get; set; }
    }

    /// <summary>A connector and its routed path.</summary>
    public sealed class ConnectorData
    {
        /// <summary>X of the source port.</summary>
        public int FromX { get; set; }

        /// <summary>Y of the source port.</summary>
        public int FromY { get; set; }

        /// <summary>Source side as a <see cref="PortSide"/> value.</summary>
        public int FromSide { get; set; }

        /// <summary>X of the target port.</summary>
        public int ToX { get; set; }

        /// <summary>Y of the target port.</summary>
        public int ToY { get; set; }

        /// <summary>Target side as a <see cref="PortSide"/> value.</summary>
        public int ToSide { get; set; }

        /// <summary>Fixed output role slot, or -1 for legacy saves without one.</summary>
        public int OutputIndex { get; set; } = Connector.UnspecifiedOutputIndex;

        /// <summary>Empty cells the connector is routed through.</summary>
        public List<CellData> Cells { get; set; } = new();
    }

    /// <summary>One routed connector cell.</summary>
    public sealed class CellData
    {
        /// <summary>Cell X coordinate.</summary>
        public int X { get; set; }

        /// <summary>Cell Y coordinate.</summary>
        public int Y { get; set; }
    }

    /// <summary>Saved state of one tech tree node.</summary>
    public sealed class TechNodeData
    {
        /// <summary>Tech node identifier.</summary>
        public string Id { get; set; } = string.Empty;

        /// <summary>Whether the node is unlocked.</summary>
        public bool IsUnlocked { get; set; }

        /// <summary>Whether the node has been purchased.</summary>
        public bool IsPurchased { get; set; }

        /// <summary>Current upgrade level for repeatable nodes.</summary>
        public int CurrentLevel { get; set; }
    }
}
