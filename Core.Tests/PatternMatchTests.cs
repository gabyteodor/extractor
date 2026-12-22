// File: PatternMatchTests.cs
// Purpose: Unit tests for the PatternMatch win condition component and its subgraph matcher.
// Spec: Section 7 - Goal & Progression
// Part of: Elemental Synthesis - Game Specification

using System.Linq;
using NUnit.Framework;
using ElementalSynthesis.Core;

namespace ElementalSynthesis.Core.Tests;

[TestFixture]
public class PatternMatchTests
{
    private static Compound HorizontalChain(int length, int nucleus = 1)
    {
        var compound = new Compound("*-*");
        for (var index = 0; index < length; index++)
        {
            var right = index < length - 1 ? 1 : 0;
            var left = index > 0 ? 1 : 0;
            compound.Atoms.Add(new PositionedAtom(
                new Atom(0, right, 0, left, nucleus), index, 0));
            if (index > 0)
                compound.Bonds.Add(new CompoundBond((index - 1, 0), (index, 0), 1));
        }
        return compound;
    }

    private static Compound VerticalChain(int length)
    {
        var compound = new Compound("| |");
        for (var index = 0; index < length; index++)
        {
            var bottom = index < length - 1 ? 1 : 0;
            var top = index > 0 ? 1 : 0;
            compound.Atoms.Add(new PositionedAtom(
                new Atom(0, 0, bottom, top, 1), 0, index));
            if (index > 0)
                compound.Bonds.Add(new CompoundBond((0, index - 1), (0, index), 1));
        }
        return compound;
    }

    private static Compound Subcompound(Compound target, int atomCount)
    {
        var included = target.Atoms.Take(atomCount).ToList();
        var compound = new Compound(target.Notation);
        foreach (var atom in included)
        {
            compound.Atoms.Add(new PositionedAtom(
                new Atom(atom.Atom.Top, atom.Atom.Right, atom.Atom.Bottom, atom.Atom.Left,
                    atom.Atom.NucleusNumber),
                atom.X, atom.Y));
        }

        foreach (var bond in target.Bonds)
        {
            if (included.Any(a => (a.X, a.Y) == bond.From) && included.Any(a => (a.X, a.Y) == bond.To))
                compound.Bonds.Add(new CompoundBond(bond.From, bond.To, bond.Strength));
        }

        return compound;
    }

    private const string TemporaryWinNotation =
        "{ ((0,0) 1 156, (0,1) 2 156, (0,2) 3 156, (0,3) 4 156), ((1,2), (2,3), (3,4)) }";

    private static Compound UserWinChain()
    {
        var compound = new Compound("| |");
        for (var index = 0; index < 4; index++)
        {
            compound.Atoms.Add(new PositionedAtom(new Atom(1, 1, 1, 1, index + 1), 0, index));
            if (index > 0)
                compound.Bonds.Add(new CompoundBond((0, index - 1), (0, index), 1));
        }
        return compound;
    }

    [Test]
    public void Match_ConfiguredWinCompound_UserChain_ReturnsFullMatch()
    {
        var win = WinCondition.FromNotation(TemporaryWinNotation).TargetCompound!;

        var result = PatternMatcher.Match(UserWinChain(), win);

        Assert.That(result, Is.EqualTo(PatternMatchOutcome.FullMatch));
    }

    [Test]
    public void Match_ConfiguredWinCompound_Subcompound_ReturnsPartialMatch()
    {
        var win = WinCondition.FromNotation(TemporaryWinNotation).TargetCompound!;

        var result = PatternMatcher.Match(Subcompound(win, 3), win);

        Assert.That(result, Is.EqualTo(PatternMatchOutcome.PartialMatch));
    }

    [Test]
    public void Match_ConfiguredWinCompound_WrongNucleus_ReturnsNoMatch()
    {
        var win = WinCondition.FromNotation(TemporaryWinNotation).TargetCompound!;
        var tested = UserWinChain();
        tested.Atoms[2].Atom.NucleusNumber = 9;

        var result = PatternMatcher.Match(tested, win);

        Assert.That(result, Is.EqualTo(PatternMatchOutcome.NoMatch));
    }

    [Test]
    public void WinCondition_FromNotation_Invalid_Throws()
    {
        Assert.That(() => WinCondition.FromNotation("{ ((0,0) 1 156), (( )) }"),
            Throws.ArgumentException);
    }

    [Test]
    public void PatternMatch_TypeId_IsPM()
    {
        var pm = new PatternMatch((0, 0));
        Assert.That(pm.TypeId, Is.EqualTo("PM"));
    }

    [Test]
    public void PatternMatch_Tier_Is25()
    {
        var pm = new PatternMatch((0, 0));
        Assert.That(pm.Tier, Is.EqualTo(25));
    }

    [Test]
    public void PatternMatch_HasOneInputAndThreeOutputs()
    {
        var pm = new PatternMatch((0, 0));

        Assert.That(pm.Inputs, Is.EqualTo((1, 1, 1, 1)));
        Assert.That(pm.Outputs, Is.EqualTo((1, 1, 1, 1)));
        Assert.That(pm.MaxConnectors, Is.EqualTo(4));
    }

    [Test]
    public void Match_IdenticalCompounds_ReturnsFullMatch()
    {
        var result = PatternMatcher.Match(HorizontalChain(3), HorizontalChain(3));

        Assert.That(result, Is.EqualTo(PatternMatchOutcome.FullMatch));
    }

    [Test]
    public void Match_Subcompound_ReturnsPartialMatch()
    {
        var result = PatternMatcher.Match(Subcompound(HorizontalChain(3), 2), HorizontalChain(3));

        Assert.That(result, Is.EqualTo(PatternMatchOutcome.PartialMatch));
    }

    [Test]
    public void Match_TranslationDoesNotMatter()
    {
        var shifted = new Compound("*-*");
        shifted.Atoms.Add(new PositionedAtom(new Atom(0, 1, 0, 0, 1), 55, 56));
        shifted.Atoms.Add(new PositionedAtom(new Atom(0, 0, 0, 1, 1), 56, 56));
        shifted.Bonds.Add(new CompoundBond((55, 56), (56, 56), 1));

        var result = PatternMatcher.Match(HorizontalChain(2), shifted);

        Assert.That(result, Is.EqualTo(PatternMatchOutcome.FullMatch));
    }

    [Test]
    public void Match_DifferentNucleus_ReturnsNoMatch()
    {
        var result = PatternMatcher.Match(HorizontalChain(2, nucleus: 2), HorizontalChain(2, nucleus: 1));

        Assert.That(result, Is.EqualTo(PatternMatchOutcome.NoMatch));
    }

    [Test]
    public void Match_DifferentElectronConfiguration_ReturnsNoMatch()
    {
        var tested = HorizontalChain(2);
        tested.Atoms[0].Atom = new Atom(1, 0, 0, 0, 1);

        var result = PatternMatcher.Match(tested, HorizontalChain(2));

        Assert.That(result, Is.EqualTo(PatternMatchOutcome.NoMatch));
    }

    [Test]
    public void Match_RotationIsNotEquivalent_ReturnsNoMatch()
    {
        var result = PatternMatcher.Match(HorizontalChain(2), VerticalChain(2));

        Assert.That(result, Is.EqualTo(PatternMatchOutcome.NoMatch));
    }

    [Test]
    public void Match_MissingLink_ReturnsNoMatch()
    {
        var target = HorizontalChain(2);
        target.Bonds.Clear();

        var result = PatternMatcher.Match(HorizontalChain(2), target);

        Assert.That(result, Is.EqualTo(PatternMatchOutcome.NoMatch));
    }

    [Test]
    public void Match_TestedLargerThanTarget_ReturnsNoMatch()
    {
        var result = PatternMatcher.Match(HorizontalChain(3), HorizontalChain(2));

        Assert.That(result, Is.EqualTo(PatternMatchOutcome.NoMatch));
    }

    [Test]
    public void Match_EmptyTarget_ReturnsNoMatch()
    {
        var result = PatternMatcher.Match(HorizontalChain(2), new Compound("*-*"));

        Assert.That(result, Is.EqualTo(PatternMatchOutcome.NoMatch));
    }

    [Test]
    public void Match_AtomOrderDoesNotMatter()
    {
        var target = HorizontalChain(2);
        target.Atoms.Clear();
        target.Atoms.Add(new PositionedAtom(new Atom(0, 0, 0, 1, 1), 1, 0));
        target.Atoms.Add(new PositionedAtom(new Atom(0, 1, 0, 0, 1), 0, 0));

        var result = PatternMatcher.Match(HorizontalChain(2), target);

        Assert.That(result, Is.EqualTo(PatternMatchOutcome.FullMatch));
    }

    [Test]
    public void Accept_FullMatch_RoutesToWinOutput()
    {
        var pm = new PatternMatch((0, 0));

        var outcome = pm.Accept(HorizontalChain(2), HorizontalChain(2));

        Assert.That(outcome, Is.EqualTo(PatternMatchOutcome.FullMatch));
        Assert.That(pm.WinCount, Is.EqualTo(1));
        Assert.That(pm.SuccessCount, Is.Zero);
        Assert.That(pm.FailCount, Is.Zero);
    }

    [Test]
    public void Accept_PartialMatch_RoutesToSuccessOutput()
    {
        var pm = new PatternMatch((0, 0));

        var outcome = pm.Accept(Subcompound(HorizontalChain(3), 2), HorizontalChain(3));

        Assert.That(outcome, Is.EqualTo(PatternMatchOutcome.PartialMatch));
        Assert.That(pm.SuccessCount, Is.EqualTo(1));
        Assert.That(pm.WinCount, Is.Zero);
        Assert.That(pm.FailCount, Is.Zero);
    }

    [Test]
    public void Accept_NoMatch_RoutesToFailOutput()
    {
        var pm = new PatternMatch((0, 0));

        var outcome = pm.Accept(HorizontalChain(2, nucleus: 2), HorizontalChain(2));

        Assert.That(outcome, Is.EqualTo(PatternMatchOutcome.NoMatch));
        Assert.That(pm.FailCount, Is.EqualTo(1));
        Assert.That(pm.SuccessCount, Is.Zero);
        Assert.That(pm.WinCount, Is.Zero);
    }

    [Test]
    public void Accept_NoWinCompound_RoutesToFailOutput()
    {
        var pm = new PatternMatch((0, 0));

        var outcome = pm.Accept(HorizontalChain(2), null);

        Assert.That(outcome, Is.EqualTo(PatternMatchOutcome.NoMatch));
        Assert.That(pm.FailCount, Is.EqualTo(1));
    }

    [Test]
    public void TryTake_FollowsQueueOrder()
    {
        var pm = new PatternMatch((0, 0));
        var first = HorizontalChain(2);
        var second = HorizontalChain(2);
        pm.Accept(first, HorizontalChain(2));
        pm.Accept(second, HorizontalChain(2));

        Assert.That(pm.TryTakeWin(out var taken), Is.True);
        Assert.That(taken, Is.SameAs(first));
        Assert.That(pm.TryTakeWin(out var next), Is.True);
        Assert.That(next, Is.SameAs(second));
        Assert.That(pm.TryTakeWin(out _), Is.False);
    }
}
