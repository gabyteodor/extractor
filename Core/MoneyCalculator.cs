// File: MoneyCalculator.cs
// Purpose: Calculates money values for atoms and compounds.
// Spec: Section 9 - Money & Economy
// Part of: Elemental Synthesis - Game Specification

using System;

namespace ElementalSynthesis.Core;

/// <summary>
/// Calculates the money value of an atom.
/// Atom money: X × (A+B+C+D) × (number of 4s)
/// where X is the nucleus number, and A,B,C,D are the electron counts on each side.
/// </summary>
public static class AtomMoneyCalculator
{
    /// <summary>
    /// Calculates the money value of an atom.
    /// Formula: X × (A+B+C+D) × (number of 4s)
    /// </summary>
    /// <param name "atom">The atom to calculate value for.</param>
    /// <returns>The money value.</returns>
    public static double CalculateMoney(Atom atom)
    {
        // Total electrons = Top + Right + Bottom + D
        int totalElectrons = atom.TotalElectrons;

        // Number of areas with exactly 4 electrons (saturated areas)
        int foursCount = 0;
        if (atom.Top == 4) foursCount++;
        if (atom.Right == 4) foursCount++;
        if (atom.Bottom == 4) foursCount++;
        if (atom.Left == 4) foursCount++;

        // Money = nucleus number × total electrons × number of 4s
        // nucleus number is the atom's type (1-99)
        double money = atom.NucleusNumber * totalElectrons * foursCount;

        return money;
    }

    /// <summary>
    /// Calculates the money value of a compound.
    /// Compound money: [Money(X1)+Money(X2)] × bond_multiplier
    /// </summary>
    /// <param name "compoundA">The first component atom.</param>
    /// <param name "compoundB">The second component atom.</param>
    /// <param name "bondMultiplier">The bond multiplier (1-4).</param>
    /// <returns>The compound money value.</returns>
    public static double CalculateCompoundMoney(Atom atomA, Atom atomB, int bondMultiplier)
    {
        double moneyA = CalculateMoney(atomA);
        double moneyB = CalculateMoney(atomB);

        double totalMoney = (moneyA + moneyB) * bondMultiplier;

        return totalMoney;
    }
}

/// <summary>
/// Bond multiplier levels: 1(weak)-4(powerful)
/// </summary>
public enum BondMultiplier
{
    /// <summary>
    /// Weak bond.
    /// </summary>
    Weak = 1,

    /// <summary>
    /// Moderate bond.
    /// </summary>
    Moderate = 2,

    /// <summary>
    /// Strong bond.
    /// </summary>
    Strong = 3,

    /// <summary>
    /// Powerful bond.
    /// </summary>
    Powerful = 4
}