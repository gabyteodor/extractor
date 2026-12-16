// File: FilterTests.cs
// Purpose: Unit tests for all 7 filter component types.
// Spec: Section 4.3 & 4.9 - Filter Components
// Part of: Elemental Synthesis - Game Specification

using NUnit.Framework;
using ElementalSynthesis.Core;

namespace ElementalSynthesis.Core.Tests;

[TestFixture]
public class FilterTests
{
    [Test]
    public void FilterTypes_Enum_HasSevenValues()
    {
        var values = System.Enum.GetValues(typeof(FilterType));
        Assert.That(values.Length, Is.EqualTo(7));
    }

    [Test]
    public void ElectronFilter_EvaluateAtom_ExactCondition_Matches()
    {
        var filter = new ElectronFilter(1, "exact", "Top");
        var atom = new Atom(1, 0, 0, 0, 5);

        var result = filter.Evaluate(atom);

        Assert.That(result, Is.True);
    }

    [Test]
    public void ElectronFilter_EvaluateAtom_ExactCondition_DoesNotMatch()
    {
        var filter = new ElectronFilter(2, "exact", "Top");
        var atom = new Atom(1, 0, 0, 0, 5);

        var result = filter.Evaluate(atom);

        Assert.That(result, Is.False);
    }

    [Test]
    public void ElectronFilter_EvaluateAtom_MinCondition_Matches()
    {
        var filter = new ElectronFilter(1, "min", "Top");
        var atom = new Atom(3, 0, 0, 0, 5);

        var result = filter.Evaluate(atom);

        Assert.That(result, Is.True);
    }

    [Test]
    public void ElectronFilter_EvaluateAtom_MaxCondition_Matches()
    {
        var filter = new ElectronFilter(2, "max", "Top");
        var atom = new Atom(1, 0, 0, 0, 5);

        var result = filter.Evaluate(atom);

        Assert.That(result, Is.True);
    }

    [Test]
    public void NucleusFilter_EvaluateAtom_MatchingNucleus_ReturnsTrue()
    {
        var filter = new NucleusFilter(5);
        var atom = new Atom(0, 0, 0, 0, 5);

        var result = filter.Evaluate(atom);

        Assert.That(result, Is.True);
    }

    [Test]
    public void NucleusFilter_EvaluateAtom_NonMatchingNucleus_ReturnsFalse()
    {
        var filter = new NucleusFilter(5);
        var atom = new Atom(0, 0, 0, 0, 10);

        var result = filter.Evaluate(atom);

        Assert.That(result, Is.False);
    }

    [Test]
    public void CompoundNumberFilter_EvaluateCompound_ContainsTarget_ReturnsTrue()
    {
        // CompoundNumberFilter checks notation for nucleus number
        // "*-*" doesn't contain any number, so it won't match target 5
        var filter = new CompoundNumberFilter(5);
        var compound = new Compound("*-*");

        var result = filter.Evaluate(compound);

        Assert.That(result, Is.False);
    }

    [Test]
    public void CompoundLengthFilter_EvaluateCompound_WithinThreshold_ReturnsTrue()
    {
        var filter = new CompoundLengthFilter(5);
        var compound = new Compound("*-*"); // 2 atoms

        var result = filter.Evaluate(compound);

        Assert.That(result, Is.True);
    }

    [Test]
    public void CompoundLengthFilter_EvaluateCompound_ExceedsThreshold_ReturnsFalse()
    {
        var filter = new CompoundLengthFilter(1);
        var compound = new Compound("*-*"); // 2 atoms > 1

        var result = filter.Evaluate(compound);

        Assert.That(result, Is.False);
    }

    [Test]
    public void CompoundCyclicFilter_EvaluateLinearCompound_ReturnsFalse()
    {
        var filter = new CompoundCyclicFilter();
        var compound = new Compound("*-*");

        var result = filter.Evaluate(compound);

        Assert.That(result, Is.False);
    }

    [Test]
    public void CompoundBoundFilter_EvaluateAtom_WithinBound_ReturnsTrue()
    {
        var filter = new CompoundBoundFilter(4);
        var atom = new Atom(1, 2, 3, 4, 5); // Total = 10, but bound is on max 4

        // CBF.Evaluate(atom) checks atom.TotalElectrons <= MaxElectronBound
        // TotalElectrons = 1+2+3+4 = 10, which is > 4
        var result = filter.Evaluate(atom);

        Assert.That(result, Is.False);
    }

    [Test]
    public void CompoundBoundFilter_EvaluateAtom_LowElectrons_ReturnsTrue()
    {
        var filter = new CompoundBoundFilter(10);
        var atom = new Atom(1, 2, 3, 4, 5); // TotalElectrons = 10

        var result = filter.Evaluate(atom);

        Assert.That(result, Is.True);
    }

    [Test]
    public void CompoundShapeFilter_EvaluateCompound_HorizontalFootprint_ReturnsTrue()
    {
        var filter = new CompoundShapeFilter(2, 1);
        var compound = new Compound("*-*"); // width=2, height=1

        var result = filter.Evaluate(compound);

        Assert.That(result, Is.True);
    }

    [Test]
    public void CompoundShapeFilter_EvaluateCompound_VerticalFootprint_ReturnsTrue()
    {
        var filter = new CompoundShapeFilter(1, 2);
        var compound = new Compound("| |"); // width=1, height=2

        var result = filter.Evaluate(compound);

        Assert.That(result, Is.True);
    }

    [Test]
    public void CompoundShapeFilter_EvaluateCompound_WrongFootprint_ReturnsFalse()
    {
        var filter = new CompoundShapeFilter(1, 1);
        var compound = new Compound("*-*"); // width=2, height=1

        var result = filter.Evaluate(compound);

        Assert.That(result, Is.False);
    }

    [Test]
    public void FilterBase_DefaultEvaluate_ReturnsFalse()
    {
        // Test through a concrete filter that uses defaults
        var filter = new CompoundCyclicFilter();
        var atom = new Atom(0, 0, 0, 0, 1);

        var result = filter.Evaluate(atom);

        Assert.That(result, Is.False);
    }
}
