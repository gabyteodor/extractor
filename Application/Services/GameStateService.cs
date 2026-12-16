// File: GameStateService.cs
// Purpose: Central game state service holding inventory, tech tree, money, and atoms.
// Part of: Elemental Synthesis - Game Specification

using System;
using System.Collections.Generic;
using System.Linq;
using ElementalSynthesis.Core;

namespace ElementalSynthesis.Application.Services;

/// <summary>
/// Holds the mutable game state: inventory, tech tree, money, and atom resources.
/// This is the single source of truth for the Application layer.
/// </summary>
public class GameStateService
{
    /// <summary>
    /// The player's inventory.
    /// </summary>
    public Inventory Inventory { get; } = new Inventory();

    /// <summary>
    /// The player's tech tree.
    /// </summary>
    public TechTree TechTree { get; } = new TechTree();

    /// <summary>
    /// The placed components on the infinite grid.
    /// </summary>
    public ComponentGrid Grid { get; } = new ComponentGrid();

    private readonly List<Connector> _connectors = new();

    /// <summary>
    /// The connectors linking component ports.
    /// </summary>
    public IReadOnlyList<Connector> Connectors => _connectors;

    /// <summary>
    /// Adds a routed connector to the game state.
    /// </summary>
    /// <param name="connector">The connector to add.</param>
    public void AddConnector(Connector connector)
    {
        ArgumentNullException.ThrowIfNull(connector);
        _connectors.Add(connector);
    }

    /// <summary>
    /// Removes a connector from the game state.
    /// </summary>
    /// <param name="connector">The connector to remove.</param>
    public void RemoveConnector(Connector connector)
    {
        _connectors.Remove(connector);
    }

    /// <summary>
    /// Removes a connector matching the specified endpoints and sides.
    /// </summary>
    /// <param name="fromX">Source component cell column.</param>
    /// <param name="fromY">Source component cell row.</param>
    /// <param name="fromSide">Source port side.</param>
    /// <param name="toX">Target component cell column.</param>
    /// <param name="toY">Target component cell row.</param>
    /// <param name="toSide">Target port side.</param>
    /// <returns>true when a matching connector was found and removed.</returns>
    public bool RemoveConnectorAt(int fromX, int fromY, PortSide fromSide, int toX, int toY, PortSide toSide)
    {
        var connector = _connectors.FirstOrDefault(c =>
            c.From == (fromX, fromY) && c.FromSide == fromSide &&
            c.To == (toX, toY) && c.ToSide == toSide);

        if (connector is null) return false;

        _connectors.Remove(connector);
        return true;
    }

    /// <summary>
    /// Removes every connector with an endpoint at a cell.
    /// </summary>
    /// <param name="x">The cell column.</param>
    /// <param name="y">The cell row.</param>
    /// <returns>The number of connectors removed.</returns>
    public int RemoveConnectorsTouching(int x, int y)
    {
        var touching = _connectors.Where(c => c.From == (x, y) || c.To == (x, y)).ToList();
        foreach (var connector in touching)
        {
            _connectors.Remove(connector);
        }

        return touching.Count;
    }

    /// <summary>
    /// Checks whether a cell is crossed by any connector path.
    /// </summary>
    /// <param name="x">The cell column.</param>
    /// <param name="y">The cell row.</param>
    /// <returns>true when a connector passes through the cell.</returns>
    public bool IsConnectorCell(int x, int y)
    {
        return _connectors.Any(c => c.Cells.Contains((x, y)));
    }

    /// <summary>
    /// The player's current money balance.
    /// </summary>
    public double Money { get; set; }

    /// <summary>
    /// The player's current atom count.
    /// </summary>
    public double Atoms { get; set; }

    /// <summary>
    /// Creates a new GameStateService with default starting resources.
    /// </summary>
    public GameStateService()
    {
        Money = 0;
        Atoms = 0;
    }
}
