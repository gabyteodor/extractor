// File: FilterTypes.cs
// Purpose: Enumerations and base types for filter components.
// Part of: Elemental Synthesis - Game Specification

namespace ElementalSynthesis.Core;

/// <summary>
/// Types of filter components available in the game.
/// </summary>
public enum FilterType
{
    /// <summary>
    /// Electron Filter: routes based on per-side electron conditions.
    /// </summary>
    ElectronFilter,

    /// <summary>
    /// Nucleus Filter: routes based on nucleus number match only.
    /// </summary>
    NucleusFilter,

    /// <summary>
    /// Compound Number Filter: detects nucleus number in compound.
    /// </summary>
    CompoundNumberFilter,

    /// <summary>
    /// Compound Length Filter: determines max atom count in compound.
    /// </summary>
    CompoundLengthFilter,

    /// <summary>
    /// Compound Cyclic Filter: detects cycles/loops in compound structure.
    /// </summary>
    CompoundCyclicFilter,

    /// <summary>
    /// Compound Bound Filter: checks electron bound count (1-4).
    /// </summary>
    CompoundBoundFilter,

    /// <summary>
    /// Compound Shape Filter: checks exact shape/grid footprint.
    /// </summary>
    CompoundShapeFilter,

    /// <summary>
    /// Compound Inert Filter: detects compounds without any open link.
    /// </summary>
    CompoundInertFilter
}

/// <summary>
/// Base interface for all filter components.
/// </summary>
public interface IFilter
{
    /// <summary>
    /// Gets the type of this filter.
    /// </summary>
    FilterType Type { get; }

    /// <summary>
    /// Evaluates whether the filter condition is met for the given atom.
    /// </summary>
    /// <param name "atom">The atom to evaluate.</param>
    /// <returns>true if the filter condition is satisfied.</returns>
    bool Evaluate(Atom atom);

    /// <summary>
    /// Evaluates whether the filter condition is met for the given compound.
    /// </summary>
    /// <param name "compound">The compound to evaluate.</param>
    /// <returns>true if the filter condition is satisfied.</returns>
    bool Evaluate(Compound compound);
}

/// <summary>
/// Base class for filter components implementing common functionality.
/// </summary>
public abstract class FilterBase : IFilter
{
    /// <summary>
    /// Gets the type of this filter.
    /// </summary>
    public FilterType Type { get; }

    protected FilterBase(FilterType type)
    {
        Type = type;
    }

    /// <summary>
    /// Default evaluation for atoms - always returns false.
    /// </summary>
    /// <param name "atom">The atom to evaluate.</param>
    /// <returns>false by default.</returns>
    public virtual bool Evaluate(Atom atom)
    {
        return false;
    }

    /// <summary>
    /// Default evaluation for compounds - always returns false.
    /// </summary>
    /// <param name "compound">The compound to evaluate.</param>
    /// <returns>false by default.</returns>
    public virtual bool Evaluate(Compound compound)
    {
        return false;
    }
}