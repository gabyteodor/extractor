// File: FilterTests.cs
// Purpose: Unit tests for filter component types.
// Spec: Section 4.3 & 4.9 - Filter Components
// Part of: Elemental Synthesis - Game Specification

using NUnit.Framework;
using ElementalSynthesis.Core;

namespace ElementalSynthesis.Core.Tests;

[TestFixture]
public class FilterTests
{
    [Test]
    public void FilterTypes_Enum_HasEightValues()
    {
        var values = System.Enum.GetValues(typeof(FilterType));
        Assert.That(values.Length, Is.EqualTo(8));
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
    public void CompoundNumberFilter_Evaluate_ContainsTarget_ReturnsTrue()
    {
        var filter = new CompoundNumberFilter((0, 0)) { Mode = "exact", Value = 7 };

        var result = filter.Evaluate(HorizontalPair(3, 7));

        Assert.That(result, Is.True);
    }

    [Test]
    public void CompoundNumberFilter_Evaluate_DoesNotContainTarget_ReturnsFalse()
    {
        var filter = new CompoundNumberFilter((0, 0)) { Mode = "exact", Value = 7 };

        var result = filter.Evaluate(HorizontalPair(3, 5));

        Assert.That(result, Is.False);
    }

    [Test]
    public void CompoundNumberFilter_Evaluate_LessCondition_ReturnsTrue()
    {
        var filter = new CompoundNumberFilter((0, 0)) { Mode = "less", Value = 5 };

        var result = filter.Evaluate(HorizontalPair(3, 7));

        Assert.That(result, Is.True);
    }

    [Test]
    public void CompoundLengthFilter_Evaluate_MatchingCount_ReturnsTrue()
    {
        var filter = new CompoundLengthFilter((0, 0)) { Mode = "exact", Value = 2 };

        var result = filter.Evaluate(HorizontalPair(1, 1));

        Assert.That(result, Is.True);
    }

    [Test]
    public void CompoundLengthFilter_Evaluate_ExceedsThreshold_ReturnsFalse()
    {
        var filter = new CompoundLengthFilter((0, 0)) { Mode = "less", Value = 2 };

        var result = filter.Evaluate(HorizontalPair(1, 1));

        Assert.That(result, Is.False);
    }

    [Test]
    public void CompoundCyclicFilter_EvaluateLinearCompound_ReturnsFalse()
    {
        var filter = new CompoundCyclicFilter((0, 0));

        var result = filter.Evaluate(HorizontalPair(1, 1));

        Assert.That(result, Is.False);
    }

    [Test]
    public void CompoundCyclicFilter_EvaluateSquareCompound_ReturnsTrue()
    {
        var filter = new CompoundCyclicFilter((0, 0));

        var result = filter.Evaluate(Square());

        Assert.That(result, Is.True);
    }

    [Test]
    public void CompoundInertFilter_EvaluateFullyBondedCompound_ReturnsTrue()
    {
        var filter = new CompoundInertFilter((0, 0));

        var result = filter.Evaluate(BondedPair());

        Assert.That(result, Is.True);
    }

    [Test]
    public void CompoundInertFilter_EvaluateUnbondedElectronSide_ReturnsFalse()
    {
        var filter = new CompoundInertFilter((0, 0));
        var compound = BondedPair();
        compound.Atoms[0].Atom.Top = 1;

        var result = filter.Evaluate(compound);

        Assert.That(result, Is.False);
    }

    [Test]
    public void CompoundInertFilter_EvaluateVerticalBond_ReturnsTrue()
    {
        var filter = new CompoundInertFilter((0, 0));

        var result = filter.Evaluate(VerticalBondedPair());

        Assert.That(result, Is.True);
    }

    [Test]
    public void CompoundInertFilter_EvaluateZeroElectronSides_ReturnsTrue()
    {
        var filter = new CompoundInertFilter((0, 0));

        var result = filter.Evaluate(new Compound(new Atom(0, 0, 0, 0, 1)));

        Assert.That(result, Is.True);
    }

    [Test]
    public void CompoundInertFilter_CountOpenLinks_CountsOnlyUnbondedElectronSides()
    {
        var compound = BondedPair();
        compound.Atoms[0].Atom.Top = 2;
        compound.Atoms[1].Atom.Bottom = 3;

        var result = CompoundInertFilter.CountOpenLinks(compound);

        Assert.That(result, Is.EqualTo(2));
    }

    [Test]
    public void CompoundInertFilter_CountOpenLinks_FourElectronSideIsOpen()
    {
        var compound = BondedPair();
        compound.Atoms[0].Atom.Top = 4;

        var result = CompoundInertFilter.CountOpenLinks(compound);

        Assert.That(result, Is.EqualTo(1));
    }

    [Test]
    public void CompoundBoundFilter_EvaluateSingleBond_ReturnsTrue()
    {
        var filter = new CompoundBoundFilter((0, 0)) { Mode = "exact", Value = 1 };

        var result = filter.Evaluate(HorizontalPair(1, 1));

        Assert.That(result, Is.True);
    }

    [Test]
    public void CompoundBoundFilter_EvaluateSquare_MatchesFourBonds()
    {
        var filter = new CompoundBoundFilter((0, 0)) { Mode = "exact", Value = 4 };

        var result = filter.Evaluate(Square());

        Assert.That(result, Is.True);
    }

    [Test]
    public void CompoundBoundFilter_EvaluateMoreThanBonds_ReturnsFalse()
    {
        var filter = new CompoundBoundFilter((0, 0)) { Mode = "more", Value = 1 };

        var result = filter.Evaluate(HorizontalPair(1, 1));

        Assert.That(result, Is.False);
    }

    [Test]
    public void CompoundBoundFilter_EvaluateFiveBonds_MatchesExactFive()
    {
        var filter = new CompoundBoundFilter((0, 0)) { Mode = "exact", Value = 5 };

        var result = filter.Evaluate(SquareWithTail());

        Assert.That(result, Is.True);
    }

    [Test]
    public void CompoundBoundFilter_EvaluateLargeValue_IsNotCappedAtFour()
    {
        var filter = new CompoundBoundFilter((0, 0)) { Mode = "less", Value = CompoundBoundFilter.MaximumValue };

        var result = filter.Evaluate(SquareWithTail());

        Assert.That(result, Is.True);
    }

    [Test]
    public void CompoundShapeFilter_EvaluateExactSkeleton_ReturnsTrue()
    {
        var filter = new CompoundShapeFilter((0, 0)) { MatchMode = CompoundShapeFilter.ExactMode };
        filter.SetLinks(SquareSkeleton());

        var result = filter.Evaluate(Square());

        Assert.That(result, Is.True);
    }

    [Test]
    public void CompoundShapeFilter_EvaluateExactSkeleton_ExtraAtomReturnsFalse()
    {
        var filter = new CompoundShapeFilter((0, 0)) { MatchMode = CompoundShapeFilter.ExactMode };
        filter.SetLinks(SquareSkeleton());

        var result = filter.Evaluate(SquareWithTail());

        Assert.That(result, Is.False);
    }

    [Test]
    public void CompoundShapeFilter_EvaluateContainsSkeleton_ExtraAtomReturnsTrue()
    {
        var filter = new CompoundShapeFilter((0, 0)) { MatchMode = CompoundShapeFilter.ContainsMode };
        filter.SetLinks(SquareSkeleton());

        var result = filter.Evaluate(SquareWithTail());

        Assert.That(result, Is.True);
    }

    [Test]
    public void CompoundShapeFilter_EvaluateContainsSkeleton_EmbeddedOffsetReturnsTrue()
    {
        var filter = new CompoundShapeFilter((0, 0)) { MatchMode = CompoundShapeFilter.ContainsMode };
        filter.SetLinks(new[] { new ShapeLink((3, 2), (4, 2)) });

        var result = filter.Evaluate(SquareWithTail());

        Assert.That(result, Is.True);
    }

    [Test]
    public void CompoundShapeFilter_EvaluateWrongOrientation_ReturnsFalse()
    {
        var filter = new CompoundShapeFilter((0, 0)) { MatchMode = CompoundShapeFilter.ExactMode };
        filter.SetLinks(new[] { new ShapeLink((0, 0), (0, 1)) });

        var result = filter.Evaluate(HorizontalPair(1, 1));

        Assert.That(result, Is.False);
    }

    [Test]
    public void CompoundShapeFilter_EvaluateAnyStrength_MatchesAnyBond()
    {
        var filter = new CompoundShapeFilter((0, 0)) { MatchMode = CompoundShapeFilter.ExactMode };
        filter.SetLinks(new[] { new ShapeLink((0, 0), (1, 0), ShapeLink.AnyStrength) });

        var result = filter.Evaluate(HorizontalPair(1, 1));

        Assert.That(result, Is.True);
    }

    [Test]
    public void CompoundShapeFilter_EvaluateRequiredStrength_MismatchReturnsFalse()
    {
        var filter = new CompoundShapeFilter((0, 0)) { MatchMode = CompoundShapeFilter.ExactMode };
        filter.SetLinks(new[] { new ShapeLink((0, 0), (1, 0), 2) });

        var result = filter.Evaluate(HorizontalPair(1, 1));

        Assert.That(result, Is.False);
    }

    [Test]
    public void CompoundShapeFilter_EvaluateRequiredStrength_MatchReturnsTrue()
    {
        var filter = new CompoundShapeFilter((0, 0)) { MatchMode = CompoundShapeFilter.ExactMode };
        filter.SetLinks(new[] { new ShapeLink((0, 0), (1, 0), 3) });

        var result = filter.Evaluate(HorizontalPair(1, 1, 3));

        Assert.That(result, Is.True);
    }

    [Test]
    public void CompoundShapeFilter_EvaluateEmptySkeleton_ReturnsFalse()
    {
        var filter = new CompoundShapeFilter((0, 0));

        var result = filter.Evaluate(HorizontalPair(1, 1));

        Assert.That(result, Is.False);
    }

    [Test]
    public void CompoundShapeFilter_SkeletonText_RoundTrips()
    {
        var links = new[]
        {
            new ShapeLink((0, 0), (1, 0)),
            new ShapeLink((1, 0), (1, 1), 4)
        };

        var decoded = CompoundShapeFilter.DecodeSkeleton(CompoundShapeFilter.EncodeSkeleton(links));

        Assert.That(decoded, Has.Count.EqualTo(2));
        Assert.That(decoded[0].From, Is.EqualTo((0, 0)));
        Assert.That(decoded[0].To, Is.EqualTo((1, 0)));
        Assert.That(decoded[0].Strength, Is.EqualTo(ShapeLink.AnyStrength));
        Assert.That(decoded[1].From, Is.EqualTo((1, 0)));
        Assert.That(decoded[1].To, Is.EqualTo((1, 1)));
        Assert.That(decoded[1].Strength, Is.EqualTo(4));
    }

    [Test]
    public void CompoundShapeFilter_DecodeSkeleton_SkipsInvalidEntries()
    {
        var decoded = CompoundShapeFilter.DecodeSkeleton("0,0>1,0:*;0,0>5,5:2;garbage;1,1>1,2:9");

        Assert.That(decoded, Has.Count.EqualTo(1));
        Assert.That(decoded[0].From, Is.EqualTo((0, 0)));
        Assert.That(decoded[0].To, Is.EqualTo((1, 0)));
    }

    [Test]
    public void CompoundNumberFilter_Update_MatchingCompound_RoutesToSuccess()
    {
        var filter = new CompoundNumberFilter((0, 0)) { Mode = "exact", Value = 5 };
        filter.EnqueueInput(new Compound(new Atom(0, 0, 0, 0, 5)));

        filter.Update(CompoundFilterComponent.BaseProcessingTimeSeconds);

        Assert.That(filter.TryTakeSuccess(out var matter), Is.True);
        Assert.That(matter, Is.Not.Null);
        Assert.That(filter.SuccessCount, Is.EqualTo(0));
    }

    [Test]
    public void CompoundNumberFilter_Update_NonMatchingCompound_RoutesToFail()
    {
        var filter = new CompoundNumberFilter((0, 0)) { Mode = "exact", Value = 5 };
        filter.EnqueueInput(new Compound(new Atom(0, 0, 0, 0, 9)));

        filter.Update(CompoundFilterComponent.BaseProcessingTimeSeconds);

        Assert.That(filter.TryTakeFail(out var matter), Is.True);
        Assert.That(matter, Is.Not.Null);
    }

    [Test]
    public void CompoundNumberFilter_Update_BeforeProcessingTime_KeepsPending()
    {
        var filter = new CompoundNumberFilter((0, 0)) { Mode = "exact", Value = 5 };
        filter.EnqueueInput(new Compound(new Atom(0, 0, 0, 0, 5)));

        filter.Update(CompoundFilterComponent.BaseProcessingTimeSeconds - 0.1);

        Assert.That(filter.SuccessCount, Is.EqualTo(0));
        Assert.That(filter.FailCount, Is.EqualTo(0));
        Assert.That(filter.PendingCount, Is.EqualTo(1));
    }

    [Test]
    public void CompoundFilter_ProcessingTime_TechReductionLowersTime()
    {
        var filter = new CompoundNumberFilter((0, 0)) { TimeReductionLevel = 50 };

        Assert.That(filter.ProcessingTimeSeconds, Is.EqualTo(8.5).Within(1e-9));
    }

    [Test]
    public void CompoundFilter_ProcessingTime_MaximumLevel_LeavesOneSecond()
    {
        var filter = new CompoundNumberFilter((0, 0))
        {
            TimeReductionLevel = FilterTimeReduction.MaximumLevel
        };

        Assert.That(filter.ProcessingTimeSeconds, Is.EqualTo(1.0).Within(1e-9));
    }

    [Test]
    public void CompoundFilter_ProcessingTime_LevelAboveMaximum_IsClampedToOneSecond()
    {
        var filter = new CompoundNumberFilter((0, 0))
        {
            TimeReductionLevel = FilterTimeReduction.MaximumLevel + 100
        };

        Assert.That(filter.ProcessingTimeSeconds, Is.EqualTo(1.0).Within(1e-9));
    }

    [Test]
    public void FilterBase_DefaultEvaluate_ReturnsFalse()
    {
        var filter = new DefaultFilter();
        var atom = new Atom(0, 0, 0, 0, 1);
        var compound = new Compound(atom);

        Assert.That(filter.Evaluate(atom), Is.False);
        Assert.That(filter.Evaluate(compound), Is.False);
    }

    private sealed class DefaultFilter : FilterBase
    {
        public DefaultFilter() : base(FilterType.ElectronFilter)
        {
        }
    }

    private static Compound BondedPair()
    {
        var compound = new Compound("*-*");
        compound.Atoms.Add(new PositionedAtom(new Atom(0, 1, 0, 0, 1), 0, 0));
        compound.Atoms.Add(new PositionedAtom(new Atom(0, 0, 0, 1, 1), 1, 0));
        compound.Bonds.Add(new CompoundBond((0, 0), (1, 0), 1));
        return compound;
    }

    private static Compound VerticalBondedPair()
    {
        var compound = new Compound("| |");
        compound.Atoms.Add(new PositionedAtom(new Atom(0, 0, 1, 0, 1), 0, 1));
        compound.Atoms.Add(new PositionedAtom(new Atom(1, 0, 0, 0, 1), 0, 0));
        compound.Bonds.Add(new CompoundBond((0, 0), (0, 1), 1));
        return compound;
    }

    private static Compound HorizontalPair(int firstNucleus, int secondNucleus, int bondStrength = 1)
    {
        var compound = new Compound("*-*");
        compound.Atoms.Add(new PositionedAtom(new Atom(1, 0, 0, 0, firstNucleus), 0, 0));
        compound.Atoms.Add(new PositionedAtom(new Atom(0, 1, 0, 0, secondNucleus), 1, 0));
        compound.Bonds.Add(new CompoundBond((0, 0), (1, 0), bondStrength));
        return compound;
    }

    private static IList<ShapeLink> SquareSkeleton() => new[]
    {
        new ShapeLink((0, 0), (1, 0)),
        new ShapeLink((1, 0), (1, 1)),
        new ShapeLink((1, 1), (0, 1)),
        new ShapeLink((0, 1), (0, 0))
    };

    private static Compound VerticalPair()
    {
        var compound = new Compound("| |");
        compound.Atoms.Add(new PositionedAtom(new Atom(1, 0, 0, 0, 1), 0, 1));
        compound.Atoms.Add(new PositionedAtom(new Atom(0, 0, 1, 0, 1), 0, 0));
        compound.Bonds.Add(new CompoundBond((0, 0), (0, 1), 1));
        return compound;
    }

    private static Compound Square()
    {
        var compound = new Compound("*-*");
        compound.Atoms.Add(new PositionedAtom(new Atom(1, 0, 0, 0, 1), 0, 0));
        compound.Atoms.Add(new PositionedAtom(new Atom(0, 1, 0, 0, 1), 1, 0));
        compound.Atoms.Add(new PositionedAtom(new Atom(0, 0, 1, 0, 1), 1, 1));
        compound.Atoms.Add(new PositionedAtom(new Atom(0, 0, 0, 1, 1), 0, 1));
        compound.Bonds.Add(new CompoundBond((0, 0), (1, 0), 1));
        compound.Bonds.Add(new CompoundBond((1, 0), (1, 1), 1));
        compound.Bonds.Add(new CompoundBond((1, 1), (0, 1), 1));
        compound.Bonds.Add(new CompoundBond((0, 1), (0, 0), 1));
        return compound;
    }

    private static Compound SquareWithTail()
    {
        var compound = Square();
        compound.Atoms.Add(new PositionedAtom(new Atom(1, 0, 0, 0, 1), 2, 0));
        compound.Bonds.Add(new CompoundBond((1, 0), (2, 0), 1));
        return compound;
    }
}
