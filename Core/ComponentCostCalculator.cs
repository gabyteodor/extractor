// File: ComponentCostCalculator.cs
// Purpose: Calculates component purchase costs and refund values.
// Spec: Section 9 - Money & Economy
// Part of: Elemental Synthesis - Game Specification

using System;
using System.Collections.Generic;

namespace ElementalSynthesis.Core;

/// <summary>
/// Calculates the money cost of buying a component instance.
/// CS, AP, EE and CON cost 1000 + 100 per existing instance; every other
/// component type costs 10000 + 500 per existing instance.
/// </summary>
public static class ComponentCostCalculator
{
    /// <summary>Base cost for CS, AP, EE and CON.</summary>
    public const double StandardBaseCost = 1000;

    /// <summary>Additional cost per existing instance for CS, AP, EE and CON.</summary>
    public const double StandardInstanceIncrement = 100;

    /// <summary>Base cost for all other component types.</summary>
    public const double OtherBaseCost = 10000;

    /// <summary>Additional cost per existing instance for all other component types.</summary>
    public const double OtherInstanceIncrement = 500;

    private static readonly HashSet<string> StandardTypes = new(StringComparer.OrdinalIgnoreCase)
    {
        "CS", "AP", "EE", "CON"
    };

    /// <summary>Whether the type uses the lower standard component price tier.</summary>
    /// <param name="typeId">Component catalog type id.</param>
    /// <returns>true for CS, AP, EE and CON.</returns>
    public static bool IsStandardType(string typeId)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(typeId);
        return StandardTypes.Contains(typeId);
    }

    /// <summary>Gets the base purchase cost for a component type.</summary>
    /// <param name="typeId">Component catalog type id.</param>
    /// <returns>1000 for CS, AP, EE and CON; 10000 otherwise.</returns>
    public static double GetBaseCost(string typeId) =>
        IsStandardType(typeId) ? StandardBaseCost : OtherBaseCost;

    /// <summary>Gets the per-existing-instance price increment for a component type.</summary>
    /// <param name="typeId">Component catalog type id.</param>
    /// <returns>100 for CS, AP, EE and CON; 500 otherwise.</returns>
    public static double GetInstanceIncrement(string typeId) =>
        IsStandardType(typeId) ? StandardInstanceIncrement : OtherInstanceIncrement;

    /// <summary>
    /// Calculates the purchase cost of the next instance of a component type.
    /// </summary>
    /// <param name="typeId">Component catalog type id.</param>
    /// <param name="existingInstanceCount">Number of instances already owned before this purchase.</param>
    /// <returns>The purchase cost in money.</returns>
    public static double CalculateCost(string typeId, int existingInstanceCount)
    {
        var count = Math.Max(0, existingInstanceCount);
        return GetBaseCost(typeId) + count * GetInstanceIncrement(typeId);
    }

    /// <summary>
    /// Gets the full refund for selling a component: 100% of the price paid.
    /// Legacy or starter components without a recorded price refund nothing.
    /// </summary>
    /// <param name="component">The component being sold.</param>
    /// <returns>The refund amount in money.</returns>
    public static double GetRefund(Component component)
    {
        ArgumentNullException.ThrowIfNull(component);
        return NormalizePrice(component.PurchasePrice);
    }

    /// <summary>Normalizes a stored price to a finite, non-negative amount.</summary>
    /// <param name="price">The stored price.</param>
    /// <returns>The normalized price.</returns>
    public static double NormalizePrice(double price) =>
        double.IsFinite(price) && price > 0 ? price : 0;
}
