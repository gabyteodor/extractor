// File: PatternMatchTests.cs
// Purpose: Unit tests for the PatternMatch win condition component and its subgraph matcher.
// Spec: Section 4.10 - Pattern Match (Win Condition)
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
        var result = PatternMatcher.Match(Subcompound(HorizontalChain(4), 3), HorizontalChain(4));

        Assert.That(result, Is.EqualTo(PatternMatchOutcome.PartialMatch));
    }

    [Test]
    public void Match_TwoAtomsOneLink_ReturnsNoMatch()
    {
        var result = PatternMatcher.Match(HorizontalChain(2), HorizontalChain(2));

        Assert.That(result, Is.EqualTo(PatternMatchOutcome.NoMatch));
    }

    [Test]
    public void Match_ThreeAtomsOneLink_ReturnsNoMatch()
    {
        var tested = HorizontalChain(3);
        tested.Bonds.RemoveAt(1);

        var result = PatternMatcher.Match(tested, HorizontalChain(3));

        Assert.That(result, Is.EqualTo(PatternMatchOutcome.NoMatch));
    }

    [Test]
    public void Match_TranslationDoesNotMatter()
    {
        var shifted = HorizontalChain(3);
        foreach (var atom in shifted.Atoms)
        {
            atom.X += 55;
            atom.Y += 56;
        }
        var shiftedBonds = shifted.Bonds
            .Select(bond => (From: (bond.From.X + 55, bond.From.Y + 56), To: (bond.To.X + 55, bond.To.Y + 56)))
            .ToList();
        shifted.Bonds.Clear();
        foreach (var (from, to) in shiftedBonds)
            shifted.Bonds.Add(new CompoundBond(from, to, 1));

        var result = PatternMatcher.Match(HorizontalChain(3), shifted);

        Assert.That(result, Is.EqualTo(PatternMatchOutcome.FullMatch));
    }

    [Test]
    public void Match_DifferentNucleus_ReturnsNoMatch()
    {
        var result = PatternMatcher.Match(HorizontalChain(3, nucleus: 2), HorizontalChain(3, nucleus: 1));

        Assert.That(result, Is.EqualTo(PatternMatchOutcome.NoMatch));
    }

    [Test]
    public void Match_DifferentElectronConfiguration_ReturnsNoMatch()
    {
        var tested = HorizontalChain(3);
        tested.Atoms[0].Atom = new Atom(1, 0, 0, 0, 1);

        var result = PatternMatcher.Match(tested, HorizontalChain(3));

        Assert.That(result, Is.EqualTo(PatternMatchOutcome.NoMatch));
    }

    [Test]
    public void Match_RotationIsNotEquivalent_ReturnsNoMatch()
    {
        var result = PatternMatcher.Match(HorizontalChain(3), VerticalChain(3));

        Assert.That(result, Is.EqualTo(PatternMatchOutcome.NoMatch));
    }

    [Test]
    public void Match_MissingLink_ReturnsNoMatch()
    {
        var target = HorizontalChain(3);
        target.Bonds.Clear();

        var result = PatternMatcher.Match(HorizontalChain(3), target);

        Assert.That(result, Is.EqualTo(PatternMatchOutcome.NoMatch));
    }

    [Test]
    public void Match_TestedLargerThanTarget_ReturnsNoMatch()
    {
        var result = PatternMatcher.Match(HorizontalChain(4), HorizontalChain(3));

        Assert.That(result, Is.EqualTo(PatternMatchOutcome.NoMatch));
    }

    [Test]
    public void Match_EmptyTarget_ReturnsNoMatch()
    {
        var result = PatternMatcher.Match(HorizontalChain(3), new Compound("*-*"));

        Assert.That(result, Is.EqualTo(PatternMatchOutcome.NoMatch));
    }

    [Test]
    public void Match_AtomOrderDoesNotMatter()
    {
        var target = HorizontalChain(3);
        var atoms = target.Atoms.Reverse().Select(atom =>
            new PositionedAtom(atom.Atom, atom.X, atom.Y)).ToList();
        target.Atoms.Clear();
        foreach (var atom in atoms) target.Atoms.Add(atom);

        var result = PatternMatcher.Match(HorizontalChain(3), target);

        Assert.That(result, Is.EqualTo(PatternMatchOutcome.FullMatch));
    }

    [Test]
    public void Update_BeforeBaseScanTime_DoesNotRoute()
    {
        var pm = new PatternMatch((0, 0));
        pm.EnqueueInput(HorizontalChain(3));

        pm.Update(PatternMatch.BaseProcessingTimeSeconds - 0.1, HorizontalChain(3));

        Assert.That(pm.WinCount + pm.SuccessCount + pm.FailCount, Is.Zero);
        Assert.That(pm.State, Is.EqualTo(ComponentState.Processing));

        pm.Update(0.1, HorizontalChain(3));

        Assert.That(pm.WinCount, Is.EqualTo(1));
    }

    [Test]
    public void Update_FullMatch_RoutesToWinOutput()
    {
        var pm = new PatternMatch((0, 0));
        pm.EnqueueInput(HorizontalChain(3));

        pm.Update(PatternMatch.BaseProcessingTimeSeconds, HorizontalChain(3));

        Assert.That(pm.WinCount, Is.EqualTo(1));
        Assert.That(pm.SuccessCount, Is.Zero);
        Assert.That(pm.FailCount, Is.Zero);
    }

    [Test]
    public void Update_PartialMatch_RoutesToSuccessOutput()
    {
        var pm = new PatternMatch((0, 0));
        pm.EnqueueInput(Subcompound(HorizontalChain(4), 3));

        pm.Update(PatternMatch.BaseProcessingTimeSeconds, HorizontalChain(4));

        Assert.That(pm.SuccessCount, Is.EqualTo(1));
        Assert.That(pm.WinCount, Is.Zero);
        Assert.That(pm.FailCount, Is.Zero);
    }

    [Test]
    public void Update_NoMatch_RoutesToFailOutput()
    {
        var pm = new PatternMatch((0, 0));
        pm.EnqueueInput(HorizontalChain(3, nucleus: 2));

        pm.Update(PatternMatch.BaseProcessingTimeSeconds, HorizontalChain(3));

        Assert.That(pm.FailCount, Is.EqualTo(1));
        Assert.That(pm.SuccessCount, Is.Zero);
        Assert.That(pm.WinCount, Is.Zero);
    }

    [Test]
    public void Update_BelowMinimumSize_RoutesToFailOutput()
    {
        var pm = new PatternMatch((0, 0));
        pm.EnqueueInput(HorizontalChain(2));

        pm.Update(PatternMatch.BaseProcessingTimeSeconds, HorizontalChain(2));

        Assert.That(pm.FailCount, Is.EqualTo(1));
        Assert.That(pm.WinCount + pm.SuccessCount, Is.Zero);
    }

    [Test]
    public void Update_NoWinCompound_RoutesToFailOutput()
    {
        var pm = new PatternMatch((0, 0));
        pm.EnqueueInput(HorizontalChain(3));

        pm.Update(PatternMatch.BaseProcessingTimeSeconds, null);

        Assert.That(pm.FailCount, Is.EqualTo(1));
    }

    [Test]
    public void Update_PatternInsightActive_CompletesInFiveSeconds()
    {
        var pm = new PatternMatch((0, 0));
        pm.EnqueueInput(HorizontalChain(3));

        pm.Update(PatternMatch.AcceleratedProcessingTimeSeconds - 0.1, HorizontalChain(3),
            patternInsightActive: true);
        Assert.That(pm.WinCount, Is.Zero);
        Assert.That(pm.State, Is.EqualTo(ComponentState.Processing));

        pm.Update(0.1, HorizontalChain(3), patternInsightActive: true);
        Assert.That(pm.WinCount, Is.EqualTo(1));
    }

    [Test]
    public void Update_PatternInsight_SnapshotsAtOperationStart()
    {
        var pm = new PatternMatch((0, 0));
        pm.EnqueueInput(HorizontalChain(3));

        // Started without Pattern Insight: activating it mid-scan must not shorten the current scan.
        pm.Update(1.0, HorizontalChain(3), patternInsightActive: false);
        pm.Update(PatternMatch.BaseProcessingTimeSeconds - 1.1, HorizontalChain(3),
            patternInsightActive: true);
        Assert.That(pm.WinCount, Is.Zero);

        pm.Update(0.1, HorizontalChain(3), patternInsightActive: false);
        Assert.That(pm.WinCount, Is.EqualTo(1));

        // Started with Pattern Insight: expiring mid-scan must not interrupt the fast scan.
        pm.EnqueueInput(HorizontalChain(3));
        pm.Update(1.0, HorizontalChain(3), patternInsightActive: true);
        pm.Update(PatternMatch.AcceleratedProcessingTimeSeconds - 1.0, HorizontalChain(3),
            patternInsightActive: false);
        Assert.That(pm.WinCount, Is.EqualTo(2));
    }

    [Test]
    public void Update_PartialMatch_RecordsInCodex()
    {
        var pm = new PatternMatch((0, 0));
        var codex = new Codex();
        var partial = Subcompound(HorizontalChain(4), 3);
        var target = HorizontalChain(4);
        pm.EnqueueInput(partial);

        pm.Update(PatternMatch.BaseProcessingTimeSeconds, target, codex: codex);

        Assert.That(codex.Count, Is.EqualTo(1));
        Assert.That(codex.Entries[0].Compound.SameAs(partial), Is.True);
        Assert.That(codex.Entries[0].FoundCount, Is.EqualTo(1));

        pm.EnqueueInput(partial);
        pm.Update(PatternMatch.BaseProcessingTimeSeconds, target, codex: codex);

        Assert.That(codex.Count, Is.EqualTo(1));
        Assert.That(codex.Entries[0].FoundCount, Is.EqualTo(2));
    }

    [Test]
    public void Update_NoMatchOrFullMatch_DoesNotRecordInCodex()
    {
        var pm = new PatternMatch((0, 0));
        var codex = new Codex();
        var target = HorizontalChain(3);

        pm.EnqueueInput(target);
        pm.Update(PatternMatch.BaseProcessingTimeSeconds, target, codex: codex);
        pm.EnqueueInput(HorizontalChain(3, nucleus: 2));
        pm.Update(PatternMatch.BaseProcessingTimeSeconds, target, codex: codex);

        Assert.That(codex.Count, Is.Zero);
    }

    [Test]
    public void TryTake_FollowsQueueOrder()
    {
        var pm = new PatternMatch((0, 0));
        var first = HorizontalChain(3);
        var second = HorizontalChain(3);
        pm.EnqueueInput(first);
        pm.EnqueueInput(second);
        pm.Update(PatternMatch.BaseProcessingTimeSeconds, HorizontalChain(3));
        pm.Update(PatternMatch.BaseProcessingTimeSeconds, HorizontalChain(3));

        Assert.That(pm.TryTakeWin(out var taken), Is.True);
        Assert.That(taken, Is.SameAs(first));
        Assert.That(pm.TryTakeWin(out var next), Is.True);
        Assert.That(next, Is.SameAs(second));
        Assert.That(pm.TryTakeWin(out _), Is.False);
    }
}
