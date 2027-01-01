// File: PowerUpState.cs
// Purpose: Owned power-up items, active timed/charged effects and their save data.
// Part of: Elemental Synthesis - Game Specification

using System;
using System.Collections.Generic;
using System.Linq;

namespace ElementalSynthesis.Core;

/// <summary>
/// One active power-up effect. Timed effects count down in game-loop seconds;
/// charge-based effects lose charges on successful actions. Targeted effects keep
/// a reference to their component's current grid/inventory location.
/// </summary>
public sealed class ActivePowerUpEffect
{
    /// <summary>The power-up kind.</summary>
    public PowerUpType Type { get; set; }

    /// <summary>The small or big tier.</summary>
    public PowerUpTier Tier { get; set; }

    /// <summary>The concrete payload rolled when the power-up was obtained.</summary>
    public string Payload { get; set; } = string.Empty;

    /// <summary>Remaining game-loop seconds for timed effects.</summary>
    public double RemainingSeconds { get; set; }

    /// <summary>Remaining charges for charge-based effects.</summary>
    public int ChargesRemaining { get; set; }

    /// <summary>The targeted component location, or null for global effects.</summary>
    public PowerUpTarget? Target { get; set; }

    /// <summary>Catalog definition for this power-up.</summary>
    public PowerUpDefinition Definition => PowerUpCatalog.Find(Type);

    /// <summary>Whether this effect counts uses rather than seconds.</summary>
    public bool IsChargeBased => Definition.IsChargeBased;

    /// <summary>Whether a targeted effect is paused because its target is stored.</summary>
    public bool IsPaused =>
        Definition.IsTargeted && Target is PowerUpTarget target && target.Kind == PowerUpTargetKind.InventorySlot;

    /// <summary>Player-facing name.</summary>
    public string Name => Definition.Name;

    /// <summary>Player-facing tier label.</summary>
    public string TierLabel => PowerUpDefinition.TierLabel(Tier);

    /// <summary>Player-facing payload description, or empty when none.</summary>
    public string PayloadDescription => PowerUpPayloads.Describe(Type, Payload);
}

/// <summary>
/// All durable power-up state for one player. Mutations are serialized by
/// <c>GameStateService</c>'s state lock.
/// </summary>
public sealed class PowerUpState
{
    /// <summary>Owned, not-yet-activated power-up items.</summary>
    public List<PowerUpItem> Owned { get; } = new();

    /// <summary>Activated power-up effects that have not expired or run out of charges.</summary>
    public List<ActivePowerUpEffect> Active { get; } = new();

    /// <summary>Lifetime count of full containers moved to inventory, manual or by gnomes.</summary>
    public int FullContainerMoves { get; set; }

    /// <summary>Progress toward the next Magic Gnomes reward (0-99).</summary>
    public int FullContainerMoveProgress => ((FullContainerMoves % 100) + 100) % 100;

    /// <summary>Whether an effect of the given type is currently active.</summary>
    public bool HasActive(PowerUpType type) =>
        Active.Any(effect => effect.Type == type && IsEffectStillActive(effect));

    /// <summary>Gets the active effect of a type, or null.</summary>
    public ActivePowerUpEffect? FindActive(PowerUpType type) =>
        Active.FirstOrDefault(effect => effect.Type == type && IsEffectStillActive(effect));

    /// <summary>
    /// Activates an item as an active effect without removing it from <see cref="Owned"/>.
    /// The caller is responsible for consuming the item and checking duplicate types.
    /// </summary>
    public ActivePowerUpEffect AddActive(PowerUpItem item, PowerUpTarget? target)
    {
        ArgumentNullException.ThrowIfNull(item);
        var definition = item.Definition;
        var effect = new ActivePowerUpEffect
        {
            Type = item.Type,
            Tier = item.Tier,
            Payload = item.Payload,
            Target = definition.IsTargeted ? target : null,
            RemainingSeconds = definition.IsChargeBased ? 0 : definition.DurationSeconds(item.Tier),
            ChargesRemaining = definition.IsChargeBased ? definition.InitialCharges(item.Tier) : 0
        };
        Active.Add(effect);
        return effect;
    }

    /// <summary>Consumes one charge and removes the effect when none remain.</summary>
    public bool ConsumeCharge(ActivePowerUpEffect effect)
    {
        ArgumentNullException.ThrowIfNull(effect);
        if (!effect.IsChargeBased || effect.ChargesRemaining <= 0) return false;
        effect.ChargesRemaining--;
        if (effect.ChargesRemaining <= 0) Active.Remove(effect);
        return true;
    }

    /// <summary>
    /// Decrements all unpaused timed effects by elapsed game-loop seconds and removes
    /// expired effects. Charge-based effects are unaffected.
    /// </summary>
    public void AdvanceTimers(double elapsedSeconds)
    {
        if (!double.IsFinite(elapsedSeconds) || elapsedSeconds <= 0) return;
        for (var index = Active.Count - 1; index >= 0; index--)
        {
            var effect = Active[index];
            if (effect.IsChargeBased || effect.IsPaused) continue;
            effect.RemainingSeconds -= elapsedSeconds;
            if (effect.RemainingSeconds <= 1e-9) Active.RemoveAt(index);
        }
    }

    /// <summary>
    /// Records one successful full-container move to inventory. Every 100th lifetime
    /// move grants a small 30-charge Magic Gnomes power-up.
    /// </summary>
    /// <returns>The granted item when this move crossed a 100-move milestone, otherwise null.</returns>
    public PowerUpItem? RecordFullContainerMove(Random? rng = null)
    {
        FullContainerMoves++;
        if (FullContainerMoves % 100 != 0) return null;
        var reward = PowerUpFactory.Create(PowerUpType.MagicGnomes, PowerUpTier.Small, rng);
        Owned.Add(reward);
        return reward;
    }

    /// <summary>Captures the active effects as an immutable lookup for one game tick.</summary>
    public PowerUpEffects CaptureEffects()
    {
        var snapshot = Active
            .Where(IsEffectStillActive)
            .Select(effect => new ActivePowerUpEffect
            {
                Type = effect.Type,
                Tier = effect.Tier,
                Payload = effect.Payload,
                RemainingSeconds = effect.RemainingSeconds,
                ChargesRemaining = effect.ChargesRemaining,
                Target = effect.Target
            })
            .ToArray();
        return new PowerUpEffects(snapshot);
    }

    /// <summary>Captures all power-up state for saving.</summary>
    public GameSaveData.PowerUpData CaptureData()
    {
        return new GameSaveData.PowerUpData
        {
            FullContainerMoves = FullContainerMoves,
            Owned = Owned.Select(item => new GameSaveData.PowerUpItemData
            {
                TypeId = item.Definition.Id,
                Tier = (int)item.Tier,
                Payload = item.Payload
            }).ToList(),
            Active = Active.Select(effect => new GameSaveData.ActivePowerUpData
            {
                TypeId = effect.Definition.Id,
                Tier = (int)effect.Tier,
                Payload = effect.Payload,
                RemainingSeconds = effect.RemainingSeconds,
                ChargesRemaining = effect.ChargesRemaining,
                TargetKind = (int)(effect.Target?.Kind ?? PowerUpTargetKind.None),
                TargetX = effect.Target?.X ?? 0,
                TargetY = effect.Target?.Y ?? 0,
                TargetSlot = effect.Target?.SlotIndex ?? -1
            }).ToList()
        };
    }

    /// <summary>
    /// Restores power-up state from a save. Unknown/invalid entries are skipped.
    /// Targeted effects are kept only when their target still exists according to
    /// <paramref name="targetValidator"/>.
    /// </summary>
    public void Restore(
        GameSaveData.PowerUpData? data,
        Func<PowerUpType, PowerUpTarget, bool>? targetValidator = null)
    {
        Owned.Clear();
        Active.Clear();
        FullContainerMoves = Math.Max(0, data?.FullContainerMoves ?? 0);
        if (data is null) return;

        foreach (var saved in data.Owned ?? new List<GameSaveData.PowerUpItemData>())
        {
            if (saved is null) continue;
            if (!PowerUpCatalog.TryFind(saved.TypeId, out var definition)) continue;
            if (!Enum.IsDefined(typeof(PowerUpTier), saved.Tier)) continue;
            var payload = saved.Payload ?? string.Empty;
            if (!PowerUpPayloads.IsValidPayload(definition.Type, payload)) continue;

            Owned.Add(new PowerUpItem
            {
                Type = definition.Type,
                Tier = (PowerUpTier)saved.Tier,
                Payload = payload
            });
        }

        foreach (var saved in data.Active ?? new List<GameSaveData.ActivePowerUpData>())
        {
            if (saved is null) continue;
            if (!PowerUpCatalog.TryFind(saved.TypeId, out var definition)) continue;
            if (!Enum.IsDefined(typeof(PowerUpTier), saved.Tier)) continue;
            var tier = (PowerUpTier)saved.Tier;
            var payload = saved.Payload ?? string.Empty;
            if (!PowerUpPayloads.IsValidPayload(definition.Type, payload)) continue;
            if (Active.Any(existing => existing.Type == definition.Type)) continue;

            PowerUpTarget? target = null;
            if (definition.IsTargeted)
            {
                if (!Enum.IsDefined(typeof(PowerUpTargetKind), saved.TargetKind)) continue;
                var kind = (PowerUpTargetKind)saved.TargetKind;
                if (kind != PowerUpTargetKind.Grid && kind != PowerUpTargetKind.InventorySlot) continue;
                var candidate = new PowerUpTarget(kind, saved.TargetX, saved.TargetY, saved.TargetSlot);
                if (targetValidator is not null && !targetValidator(definition.Type, candidate)) continue;
                target = candidate;
            }

            if (definition.IsChargeBased)
            {
                var charges = Math.Min(saved.ChargesRemaining, definition.InitialCharges(tier));
                if (charges <= 0) continue;
                Active.Add(new ActivePowerUpEffect
                {
                    Type = definition.Type,
                    Tier = tier,
                    Payload = payload,
                    ChargesRemaining = charges,
                    Target = target
                });
            }
            else
            {
                if (!double.IsFinite(saved.RemainingSeconds) || saved.RemainingSeconds <= 0) continue;
                Active.Add(new ActivePowerUpEffect
                {
                    Type = definition.Type,
                    Tier = tier,
                    Payload = payload,
                    RemainingSeconds = saved.RemainingSeconds,
                    Target = target
                });
            }
        }
    }

    private static bool IsEffectStillActive(ActivePowerUpEffect effect) =>
        effect.IsChargeBased ? effect.ChargesRemaining > 0 : effect.RemainingSeconds > 1e-9;
}

/// <summary>
/// Immutable lookup of active effects for one game-loop tick. Targeted effects are
/// looked up by grid position so stored (paused) targets do not apply.
/// </summary>
public sealed class PowerUpEffects
{
    /// <summary>An empty effect snapshot.</summary>
    public static PowerUpEffects Empty { get; } = new(Array.Empty<ActivePowerUpEffect>());

    private readonly ActivePowerUpEffect[] _active;
    private readonly Dictionary<(int X, int Y), ActivePowerUpEffect> _targeted = new();

    internal PowerUpEffects(IEnumerable<ActivePowerUpEffect> active)
    {
        _active = active.ToArray();
        foreach (var effect in _active)
        {
            if (effect.Target is not { Kind: PowerUpTargetKind.Grid } target) continue;
            if (!effect.Definition.IsTargeted) continue;
            _targeted[(target.X, target.Y)] = effect;
        }
    }

    /// <summary>Whether Overclock is active for filters starting in this tick.</summary>
    public bool OverclockActive => HasGlobal(PowerUpType.Overclock);

    /// <summary>Whether Useless is active for sales in this tick.</summary>
    public bool UselessActive => HasGlobal(PowerUpType.Useless);

    /// <summary>Whether Market Boom is active for sales in this tick.</summary>
    public bool MarketBoomActive => HasGlobal(PowerUpType.MarketBoom);

    /// <summary>Whether Elemental Vision is active.</summary>
    public bool ElementalVisionActive => HasGlobal(PowerUpType.ElementalVision);

    /// <summary>Whether Surveyor's Charter is active.</summary>
    public bool SurveyorsCharterActive => HasGlobal(PowerUpType.SurveyorsCharter);

    /// <summary>Whether Pattern Insight is active (Pattern Match scans in 5 seconds).</summary>
    public bool PatternInsightActive => HasGlobal(PowerUpType.PatternInsight);

    /// <summary>Whether Overcharge is active on an Atom Producer at the position.</summary>
    public bool IsOverchargeActive((int X, int Y) position) =>
        HasTargeted(position, PowerUpType.Overcharge);

    /// <summary>Whether Full Circle is active on a Link Enhancer at the position.</summary>
    public bool IsFullCircleActive((int X, int Y) position) =>
        HasTargeted(position, PowerUpType.FullCircle);

    /// <summary>Whether We are rich! is active on a Compound Enricher at the position.</summary>
    public bool IsWeAreRichActive((int X, int Y) position) =>
        HasTargeted(position, PowerUpType.WeAreRich);

    /// <summary>Whether Stabilizer Field is active on a Compound Enricher at the position.</summary>
    public bool IsStabilizerFieldActive((int X, int Y) position) =>
        HasTargeted(position, PowerUpType.StabilizerField);

    /// <summary>Gets the Stable Production blueprint for a targeted producer, if active.</summary>
    public bool TryGetStableBlueprint((int X, int Y) position, out Atom blueprint)
    {
        blueprint = null!;
        if (!_targeted.TryGetValue(position, out var effect)
            || effect.Type != PowerUpType.StableProduction) return false;
        return PowerUpPayloads.TryParseStableBlueprint(effect.Payload, out blueprint);
    }

    /// <summary>Gets the Side Odds payload for a targeted producer, if active.</summary>
    public bool TryGetSideOdds((int X, int Y) position, out SideOddsPayload payload)
    {
        payload = default;
        if (!_targeted.TryGetValue(position, out var effect)
            || effect.Type != PowerUpType.SideOdds) return false;
        return PowerUpPayloads.TryParseSideOdds(effect.Payload, out payload);
    }

    private bool HasGlobal(PowerUpType type) =>
        _active.Any(effect => effect.Type == type
            && (effect.Definition.IsChargeBased ? effect.ChargesRemaining > 0 : effect.RemainingSeconds > 1e-9));

    private bool HasTargeted((int X, int Y) position, PowerUpType type) =>
        _targeted.TryGetValue(position, out var effect) && effect.Type == type;
}
