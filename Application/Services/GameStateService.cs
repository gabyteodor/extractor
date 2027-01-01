// File: GameStateService.cs
// Purpose: Central synchronized game state, production ticking, and starter network setup.
// Part of: Elemental Synthesis - Game Specification

using System;
using System.Collections.Generic;
using System.Linq;
using ElementalSynthesis.Core;

namespace ElementalSynthesis.Application.Services;

/// <summary>
/// Holds the mutable game state and coordinates production updates.
/// </summary>
public partial class GameStateService
{
    private const double WorkingIndicatorSeconds = 0.6;
    private readonly object _syncRoot = new();
    private readonly List<Connector> _connectors = new();
    private readonly Dictionary<Connector, double> _connectionActivity = new();

    /// <summary>
    /// Raised after production or configuration changes.
    /// </summary>
    public event EventHandler? Changed;

    /// <summary>
    /// The player's inventory.
    /// </summary>
    public Inventory Inventory { get; } = new();

    /// <summary>
    /// The player's tech tree.
    /// </summary>
    public TechTree TechTree { get; } = new();

    /// <summary>
    /// The player's exploration atlas.
    /// </summary>
    public Atlas Atlas { get; } = new();

    /// <summary>
    /// The server-wide win compound shared by every player.
    /// </summary>
    public WinCondition WinCondition { get; }

    /// <summary>
    /// The placed components on the infinite grid.
    /// </summary>
    public ComponentGrid Grid { get; } = new();

    /// <summary>
    /// The connectors linking component ports.
    /// </summary>
    public IReadOnlyList<Connector> Connectors
    {
        get
        {
            lock (_syncRoot) return _connectors.ToArray();
        }
    }

    /// <summary>
    /// Gets the total atom count stored in containers on the grid and in inventory.
    /// </summary>
    public int StoredAtomCount
    {
        get
        {
            lock (_syncRoot)
            {
                return Grid.Components.OfType<MatterContainer>()
                    .Concat(Inventory.Slots.Select(slot => slot.Component).OfType<MatterContainer>())
                    .Sum(container => container.StoredAtomCount);
            }
        }
    }

    /// <summary>
    /// The player's current money balance.
    /// </summary>
    public double Money { get; set; }

    /// <summary>
    /// The player's research atom count.
    /// </summary>
    public double Atoms { get; set; }

    /// <summary>
    /// Creates a game state, optionally with the starter production network.
    /// </summary>
    public GameStateService(bool includeStarterNetwork = false, WinCondition? winCondition = null)
    {
        WinCondition = winCondition ?? new WinCondition();
        if (includeStarterNetwork) InitializeStarterNetwork();
    }

    /// <summary>
    /// Advances production and returns the number of production components processed.
    /// </summary>
    public int Advance(double elapsedSeconds)
    {
        int processed;
        lock (_syncRoot)
        {
            var compoundLogStarts = Grid.Components
                .Where(IsCompoundProducer)
                .Select(component => (Component: component, LogCount: component.Log.Count))
                .ToList();
            var questLogStarts = Quests.ActiveCount > 0
                ? Grid.Components
                    .Where(IsQuestProducer)
                    .Select(component => (Component: component, LogCount: component.Log.Count))
                    .ToList()
                : new List<(Component Component, int LogCount)>();
            var codexCountBefore = Codex.Count;
            var tick = new GameTick(
                Grid.Components, mediator: null, _connectors, WinCondition.TargetCompound, PowerUps, Codex);
            tick.Tick(elapsedSeconds);
            ProcessMagicGnomesLocked();
            UpdateConnectionActivity(elapsedSeconds, tick);
            processed = tick.ComponentsProcessed;

            var producedCompounds = new List<Compound>();
            foreach (var (component, logCount) in compoundLogStarts)
            {
                for (var index = logCount; index < component.Log.Count; index++)
                {
                    var entry = component.Log[index];
                    if (entry.Matter is not null
                        && string.Equals(entry.Action, Component.ProducedCompoundAction, StringComparison.Ordinal))
                    {
                        producedCompounds.Add(entry.Matter);
                    }
                }
            }

            EvaluateTickQuestsLocked(questLogStarts);
            EvaluateTickAchievementsLocked(
                tick.ContainerFilledThisTick,
                producedCompounds,
                Codex.Count > codexCountBefore);
        }

        Changed?.Invoke(this, EventArgs.Empty);
        return processed;
    }

    private static bool IsCompoundProducer(Component component) =>
        component is AtomicFuser or CompoundFuser or LinkEnhancer or CompoundEnricher or CompoundEnhancer
            or CompoundSplitter;

    private static bool IsQuestProducer(Component component) =>
        component is AtomProducer or AtomAcceleratorComponent or AtomColliderComponent or EnhancerComponent
            or AtomicFuser or CompoundFuser or LinkEnhancer or CompoundEnricher or CompoundEnhancer
            or CompoundSplitter;

    /// <summary>
    /// Raises <see cref="Changed"/> after a handler completes an atomic mutation.
    /// </summary>
    public void NotifyChanged() => Changed?.Invoke(this, EventArgs.Empty);

    /// <summary>
    /// Upgrades an emitter's rate and charge capability.
    /// </summary>
    /// <summary>
    /// Configures an Electron Filter's per-side conditions.
    /// </summary>
    public bool TryConfigureElectronFilter(
        (int X, int Y) position,
        string topMode, int topValue,
        string rightMode, int rightValue,
        string bottomMode, int bottomValue,
        string leftMode, int leftValue,
        out string? error)
    {
        error = null;
        lock (_syncRoot)
        {
            if (Grid.GetAt(position.X, position.Y) is not ElectronFilterComponent filter)
            {
                error = $"No Electron Filter at ({position.X}, {position.Y})";
                return false;
            }

            filter.TopMode = NormalizeMode(topMode);
            filter.TopValue = ClampValue(topValue);
            filter.RightMode = NormalizeMode(rightMode);
            filter.RightValue = ClampValue(rightValue);
            filter.BottomMode = NormalizeMode(bottomMode);
            filter.BottomValue = ClampValue(bottomValue);
            filter.LeftMode = NormalizeMode(leftMode);
            filter.LeftValue = ClampValue(leftValue);
        }

        Changed?.Invoke(this, EventArgs.Empty);
        return true;
    }

    private static string NormalizeMode(string mode) =>
        mode?.ToLowerInvariant() switch
        {
            "exact" or "less" or "more" => mode.ToLowerInvariant(),
            _ => "any"
        };

    private static int ClampValue(int value) => Math.Clamp(value, 0, 4);

    /// <summary>
    /// Configures a Nucleus Filter's condition.
    /// </summary>
    public bool TryConfigureNucleusFilter((int X, int Y) position, string mode, int value, out string? error)
    {
        error = null;
        lock (_syncRoot)
        {
            if (Grid.GetAt(position.X, position.Y) is not NucleusFilterComponent filter)
            {
                error = $"No Nucleus Filter at ({position.X}, {position.Y})";
                return false;
            }

            filter.Mode = NormalizeNucleusMode(mode);
            filter.Value = Math.Clamp(value, 1, 99);
        }

        Changed?.Invoke(this, EventArgs.Empty);
        return true;
    }

    private static string NormalizeNucleusMode(string mode) =>
        mode?.ToLowerInvariant() switch
        {
            "exact" or "less" or "more" => mode.ToLowerInvariant(),
            _ => "any"
        };

    /// <summary>
    /// Configures the mode/value condition of a CNF, CLF or CBF compound filter.
    /// </summary>
    public bool TryConfigureCompoundFilter((int X, int Y) position, string mode, int value, out string? error)
    {
        error = null;
        lock (_syncRoot)
        {
            if (Grid.GetAt(position.X, position.Y) is not CompoundFilterComponent filter)
            {
                error = $"No Compound Filter at ({position.X}, {position.Y})";
                return false;
            }

            var normalized = NormalizeNucleusMode(mode);
            switch (filter)
            {
                case CompoundNumberFilter numberFilter:
                    numberFilter.Mode = normalized;
                    numberFilter.Value = Math.Clamp(value, 1, 99);
                    break;
                case CompoundLengthFilter lengthFilter:
                    lengthFilter.Mode = normalized;
                    lengthFilter.Value = Math.Clamp(value, 1, 99);
                    break;
                case CompoundBoundFilter boundFilter:
                    boundFilter.Mode = normalized;
                    boundFilter.Value = Math.Clamp(value, CompoundBoundFilter.MinimumValue, CompoundBoundFilter.MaximumValue);
                    break;
                default:
                    error = $"{filter.TypeId} has no mode/value condition";
                    return false;
            }
        }

        Changed?.Invoke(this, EventArgs.Empty);
        return true;
    }

    /// <summary>
    /// Configures the match mode and drawn skeleton of a CSF compound filter.
    /// </summary>
    public bool TryConfigureCompoundShapeFilter((int X, int Y) position, string mode,
        IReadOnlyList<ShapeLink>? links, out string? error)
    {
        error = null;
        lock (_syncRoot)
        {
            if (Grid.GetAt(position.X, position.Y) is not CompoundShapeFilter filter)
            {
                error = $"No Compound Shape Filter at ({position.X}, {position.Y})";
                return false;
            }

            filter.MatchMode = string.Equals(mode, CompoundShapeFilter.ContainsMode, StringComparison.OrdinalIgnoreCase)
                ? CompoundShapeFilter.ContainsMode
                : CompoundShapeFilter.ExactMode;
            filter.SetLinks(links);
        }

        Changed?.Invoke(this, EventArgs.Empty);
        return true;
    }

    /// <summary>
    /// Upgrades the global Nucleus Filter processing-time reduction.
    /// </summary>
    public bool TryUpgradeNucleusFilterTime(out string? error)
    {
        error = null;
        lock (_syncRoot)
        {
            var node = TechTree.GetNode("nf_time_reduction");
            if (node is null)
            {
                error = "Nucleus Filter time reduction tech node not found.";
                return false;
            }

            var currentLevel = node.CurrentLevel;
            if (currentLevel >= node.MaxLevel)
            {
                error = $"Nucleus Filter time reduction is already at maximum level ({node.MaxLevel}).";
                return false;
            }

            var costMoney = 50 * (currentLevel + 1);

            if (Money < costMoney)
            {
                error = $"Not enough money. Need {costMoney:F0} to upgrade to level {currentLevel + 1}.";
                return false;
            }

            Money -= costMoney;
            node.CurrentLevel++;
            node.IsPurchased = true;
            node.IsUnlocked = true;
        }

        ApplyPurchasedTechEffects();
        Changed?.Invoke(this, EventArgs.Empty);
        return true;
    }

    /// <summary>
    /// Upgrades the global Compound Filter processing-time reduction.
    /// </summary>
    public bool TryUpgradeCompoundFilterTime(out string? error)
    {
        error = null;
        lock (_syncRoot)
        {
            var node = TechTree.GetNode("cf_time_reduction");
            if (node is null)
            {
                error = "Compound Filter time reduction tech node not found.";
                return false;
            }

            var currentLevel = node.CurrentLevel;
            if (currentLevel >= node.MaxLevel)
            {
                error = $"Compound Filter time reduction is already at maximum level ({node.MaxLevel}).";
                return false;
            }

            var costMoney = 50 * (currentLevel + 1);

            if (Money < costMoney)
            {
                error = $"Not enough money. Need {costMoney:F0} to upgrade to level {currentLevel + 1}.";
                return false;
            }

            Money -= costMoney;
            node.CurrentLevel++;
            node.IsPurchased = true;
            node.IsUnlocked = true;
        }

        ApplyPurchasedTechEffects();
        Changed?.Invoke(this, EventArgs.Empty);
        return true;
    }

    /// <summary>
    /// Upgrades the global Atom Accelerator processing-time reduction.
    /// </summary>
    public bool TryUpgradeAtomAcceleratorTime(out string? error)
    {
        error = null;
        lock (_syncRoot)
        {
            var node = TechTree.GetNode("aa_time_reduction");
            if (node is null)
            {
                error = "Atom Accelerator time reduction tech node not found.";
                return false;
            }

            var currentLevel = node.CurrentLevel;
            if (currentLevel >= 99)
            {
                error = "Atom Accelerator time reduction is already at maximum level (99).";
                return false;
            }

            var costMoney = 50 * (currentLevel + 1);

            if (Money < costMoney)
            {
                error = $"Not enough money. Need {costMoney:F0} to upgrade to level {currentLevel + 1}.";
                return false;
            }

            Money -= costMoney;
            node.CurrentLevel++;
            node.IsPurchased = true;
            node.IsUnlocked = true;
        }

        ApplyPurchasedTechEffects();
        Changed?.Invoke(this, EventArgs.Empty);
        return true;
    }

    /// <summary>
    /// Upgrades the global Atom Collider processing-time reduction.
    /// </summary>
    public bool TryUpgradeAtomColliderTime(out string? error)
    {
        error = null;
        lock (_syncRoot)
        {
            var node = TechTree.GetNode("ac_time_reduction");
            if (node is null)
            {
                error = "Atom Collider time reduction tech node not found.";
                return false;
            }

            var currentLevel = node.CurrentLevel;
            if (currentLevel >= AtomColliderComponent.MaximumTimeReductionLevel)
            {
                error = $"Atom Collider time reduction is already at maximum level ({AtomColliderComponent.MaximumTimeReductionLevel}).";
                return false;
            }

            var costMoney = 50 * (currentLevel + 1);

            if (Money < costMoney)
            {
                error = $"Not enough money. Need {costMoney:F0} to upgrade to level {currentLevel + 1}.";
                return false;
            }

            Money -= costMoney;
            node.CurrentLevel++;
            node.IsPurchased = true;
            node.IsUnlocked = true;
        }

        ApplyPurchasedTechEffects();
        Changed?.Invoke(this, EventArgs.Empty);
        return true;
    }

    /// <summary>
    /// Upgrades the global Compound Enricher success chance.
    /// </summary>
    public bool TryUpgradeCompoundEnricherSuccess(out string? error)
    {
        error = null;
        lock (_syncRoot)
        {
            var node = TechTree.GetNode("ce_success");
            if (node is null)
            {
                error = "Compound Enricher success chance tech node not found.";
                return false;
            }

            var currentLevel = node.CurrentLevel;
            if (currentLevel >= CompoundEnricher.MaximumSuccessChanceLevel)
            {
                error = $"Compound Enricher success chance is already at maximum level ({CompoundEnricher.MaximumSuccessChanceLevel}).";
                return false;
            }

            var costMoney = 50 * (currentLevel + 1);

            if (Money < costMoney)
            {
                error = $"Not enough money. Need {costMoney:F0} to upgrade to level {currentLevel + 1}.";
                return false;
            }

            Money -= costMoney;
            node.CurrentLevel++;
            node.IsPurchased = true;
            node.IsUnlocked = true;
        }

        ApplyPurchasedTechEffects();
        Changed?.Invoke(this, EventArgs.Empty);
        return true;
    }

    /// <summary>
    /// Configures a Rotator's direction.
    /// </summary>
    public bool TryConfigureRotator((int X, int Y) position, string direction, out string? error)
    {
        error = null;
        lock (_syncRoot)
        {
            if (Grid.GetAt(position.X, position.Y) is not RotatorComponent rotator)
            {
                error = $"No Rotator at ({position.X}, {position.Y})";
                return false;
            }

            rotator.Direction = direction?.ToLowerInvariant() == "counterclockwise"
                ? "counterclockwise"
                : "clockwise";
        }

        Changed?.Invoke(this, EventArgs.Empty);
        return true;
    }

    public bool UpgradeElectronEmitter((int X, int Y) position, out string? error)
    {
        const int upgradeCost = 10;
        error = null;
        bool upgraded;
        lock (_syncRoot)
        {
            if (Grid.GetAt(position.X, position.Y) is not ElectronEmitter emitter)
            {
                error = $"No Electron Emitter at ({position.X}, {position.Y})";
                return false;
            }

            if (emitter.UpgradeLevel >= ElectronEmitter.MaximumUpgradeLevel)
            {
                error = $"Electron Emitter is already at maximum level ({ElectronEmitter.MaximumUpgradeLevel})";
                return false;
            }

            if (Money < upgradeCost)
            {
                error = $"Not enough money: {upgradeCost} required";
                return false;
            }

            upgraded = emitter.Upgrade();
            if (upgraded)
            {
                Money -= upgradeCost;
                foreach (var producer in Grid.Components.OfType<AtomProducer>())
                    producer.SetMaximumElectronsPerAtom(GetChargeLimit(producer));
            }
        }

        if (upgraded) Changed?.Invoke(this, EventArgs.Empty);
        return upgraded;
    }

    /// <summary>
    /// Upgrades the global Electron Filter processing-time reduction.
    /// </summary>
    public bool TryUpgradeElectronFilterTime(out string? error)
    {
        error = null;
        lock (_syncRoot)
        {
            var node = TechTree.GetNode("ef_time_reduction");
            if (node is null)
            {
                error = "Electron Filter time reduction tech node not found.";
                return false;
            }

            var currentLevel = node.CurrentLevel;
            if (currentLevel >= node.MaxLevel)
            {
                error = $"Electron Filter time reduction is already at maximum level ({node.MaxLevel}).";
                return false;
            }

            var costMoney = 50 * (currentLevel + 1);

            if (Money < costMoney)
            {
                error = $"Not enough money. Need {costMoney:F0} to upgrade to level {currentLevel + 1}.";
                return false;
            }

            Money -= costMoney;
            node.CurrentLevel++;
            node.IsPurchased = true;
            node.IsUnlocked = true;
        }

        ApplyPurchasedTechEffects();
        Changed?.Invoke(this, EventArgs.Empty);
        return true;
    }

    /// <summary>
    /// Gets the current charge limit for a producer.
    /// </summary>
    public int GetAtomProducerChargeLimit(AtomProducer producer)
    {
        lock (_syncRoot) return GetChargeLimit(producer);
    }

    /// <summary>
    /// Gets the current visual state for a connection, with blocked taking precedence over working.
    /// </summary>
    public ConnectionVisualState GetConnectionVisualState(Connector connector)
    {
        ArgumentNullException.ThrowIfNull(connector);
        lock (_syncRoot)
        {
            var source = Grid.GetAt(connector.From.X, connector.From.Y);
            var target = Grid.GetAt(connector.To.X, connector.To.Y);
            if (source is null || target is null || IsComponentBlocked(source) || IsComponentBlocked(target))
                return ConnectionVisualState.Blocked;

            return _connectionActivity.GetValueOrDefault(connector) > 0
                ? ConnectionVisualState.Working
                : ConnectionVisualState.Default;
        }
    }

    /// <summary>
    /// Checks whether a component is output-blocked, full, or in an error state.
    /// </summary>
    public static bool IsComponentBlocked(Component component)
    {
        ArgumentNullException.ThrowIfNull(component);
        return component.State is ComponentState.WaitingOutput or ComponentState.Error
            || component is MatterContainer { IsFull: true };
    }

    /// <summary>
    /// Checks whether a component with multiple input sides is missing some inputs
    /// and has no output connected, meaning it cannot currently produce anything.
    /// Components with zero or one input side never warn, so emitters and stabilizers
    /// with unused outputs are not flagged.
    /// </summary>
    public bool HasMissingInputsAndNoOutputs(Component component)
    {
        ArgumentNullException.ThrowIfNull(component);
        lock (_syncRoot)
        {
            // Sides that can accept input.
            var inputSides = Enum.GetValues<PortSide>()
                .Where(side => PortCapacity(component.Inputs, side) > 0)
                .ToArray();

            // Only applies to components with multiple input sides.
            if (inputSides.Length <= 1) return false;

            // Not every input side is connected.
            var allInputsConnected = inputSides.All(side =>
                _connectors.Any(connector =>
                    connector.To == component.Position && connector.ToSide == side));
            if (allInputsConnected) return false;

            // No output side is connected.
            var outputSides = Enum.GetValues<PortSide>()
                .Where(side => PortCapacity(component.Outputs, side) > 0);
            var anyOutputConnected = outputSides.Any(side =>
                _connectors.Any(connector =>
                    connector.From == component.Position && connector.FromSide == side));
            if (anyOutputConnected) return false;

            return true;
        }
    }

    /// <summary>
    /// Installs the baseline EE + CS to AP to CON network when the grid is empty.
    /// </summary>
    public void InitializeStarterNetwork()
    {
        lock (_syncRoot)
        {
            if (Grid.Count > 0) return;

            var emitter = new ElectronEmitter((-1, -2));
            var stabilizer = new CoreStabilizer((-1, 2));
            var producer = new AtomProducer((0, 0));
            var container = new MatterContainer((1, 0));
            Grid.TryPlace(emitter);
            Grid.TryPlace(stabilizer);
            Grid.TryPlace(producer);
            Grid.TryPlace(container);

            _connectors.Add(new Connector(emitter.Position, PortSide.Bottom, producer.Position, PortSide.Top,
                new[] { (-1, -1), (0, -1) }, 0));
            _connectors.Add(new Connector(stabilizer.Position, PortSide.Top, producer.Position, PortSide.Bottom,
                new[] { (-1, 1), (0, 1) }, 0));
            _connectors.Add(new Connector(producer.Position, PortSide.Right, container.Position, PortSide.Left,
                Array.Empty<(int X, int Y)>(), 0));
        }
    }

    /// <summary>
    /// Adds a routed connector to the game state, assigning the lowest free output
    /// role when the connector does not specify one.
    /// </summary>
    /// <param name="connector">The connector to add.</param>
    public void AddConnector(Connector connector)
    {
        ArgumentNullException.ThrowIfNull(connector);
        lock (_syncRoot)
        {
            if (connector.OutputIndex == Connector.UnspecifiedOutputIndex)
            {
                var source = Grid.GetAt(connector.From.X, connector.From.Y);
                if (source is not null)
                {
                    var outputIndex = ConnectionRules.FindFreeOutputIndex(
                        connector.From, source.TypeId, _connectors);
                    if (outputIndex != Connector.UnspecifiedOutputIndex)
                        connector = connector with { OutputIndex = outputIndex };
                }
            }

            _connectors.Add(connector);
        }
    }

    /// <summary>
    /// Inserts a connector at a specific position in the connector list.
    /// </summary>
    /// <param name="index">The requested list position, clamped to the list bounds.</param>
    /// <param name="connector">The connector to insert without changing its output role.</param>
    public void AddConnectorAt(int index, Connector connector)
    {
        ArgumentNullException.ThrowIfNull(connector);
        lock (_syncRoot) _connectors.Insert(Math.Clamp(index, 0, _connectors.Count), connector);
    }

    /// <summary>
    /// Removes a connector from the game state.
    /// </summary>
    public void RemoveConnector(Connector connector)
    {
        lock (_syncRoot) _connectors.Remove(connector);
    }

    /// <summary>
    /// Removes a connector matching the specified endpoints and sides.
    /// </summary>
    public bool RemoveConnectorAt(int fromX, int fromY, PortSide fromSide, int toX, int toY, PortSide toSide)
    {
        lock (_syncRoot)
        {
            var connector = _connectors.FirstOrDefault(c =>
                c.From == (fromX, fromY) && c.FromSide == fromSide &&
                c.To == (toX, toY) && c.ToSide == toSide);
            if (connector is null) return false;
            _connectors.Remove(connector);
            return true;
        }
    }

    /// <summary>
    /// Removes every connector with an endpoint at a cell.
    /// </summary>
    public int RemoveConnectorsTouching(int x, int y)
    {
        lock (_syncRoot)
        {
            var touching = _connectors.Where(c => c.From == (x, y) || c.To == (x, y)).ToList();
            foreach (var connector in touching) _connectors.Remove(connector);
            return touching.Count;
        }
    }

    /// <summary>
    /// Checks whether a cell is crossed by any connector path.
    /// </summary>
    public bool IsConnectorCell(int x, int y)
    {
        lock (_syncRoot) return _connectors.Any(c => c.Cells.Contains((x, y)));
    }

    private void UpdateConnectionActivity(double elapsedSeconds, GameTick tick)
    {
        foreach (var entry in _connectionActivity.ToArray())
        {
            if (!_connectors.Contains(entry.Key) || entry.Value <= elapsedSeconds)
                _connectionActivity.Remove(entry.Key);
            else
                _connectionActivity[entry.Key] = entry.Value - elapsedSeconds;
        }

        foreach (var transfer in tick.TransferredByConnector.Where(entry => entry.Value > 0))
            _connectionActivity[transfer.Key] = WorkingIndicatorSeconds;
    }

    private static int PortCapacity((int Top, int Right, int Bottom, int Left) ports, PortSide side) => side switch
    {
        PortSide.Top => ports.Top,
        PortSide.Right => ports.Right,
        PortSide.Bottom => ports.Bottom,
        PortSide.Left => ports.Left,
        _ => 0
    };

    private int GetChargeLimit(AtomProducer producer)
    {
        var byPosition = Grid.Components.ToDictionary(component => component.Position);
        return GameTick.GetMaximumElectronsPerAtom(byPosition, _connectors, producer);
    }
}
