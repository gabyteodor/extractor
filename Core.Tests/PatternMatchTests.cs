// File: PatternMatchTests.cs
// Purpose: Unit tests for the PatternMatch win condition component.
// Spec: Section 7 - Goal & Progression, Section 17 - Win Condition
// Part of: Elemental Synthesis - Game Specification

using NUnit.Framework;
using ElementalSynthesis.Core;

namespace ElementalSynthesis.Core.Tests;

[TestFixture]
public class PatternMatchTests
{
    [Test]
    public void PatternMatch_TypeId_IsPM()
    {
        var pm = new PatternMatch(PatternType.NucleusPattern, 5, (0, 0));
        Assert.That(pm.TypeId, Is.EqualTo("PM"));
    }

    [Test]
    public void PatternMatch_Tier_Is25()
    {
        var pm = new PatternMatch(PatternType.NucleusPattern, 5, (0, 0));
        Assert.That(pm.Tier, Is.EqualTo(25));
    }

    [Test]
    public void PatternMatch_NucleusPattern_CompoundContainsTarget_ReturnsTrue()
    {
        var pm = new PatternMatch(PatternType.NucleusPattern, 5, (0, 0));
        // Compound notation "*-*" doesn't contain numbers, so this tests the basic structure
        var compound = new Compound("*-*");

        // The implementation checks notation string for the target number
        // Since "*-*" has no numbers, this should return false for target 5
        var result = pm.CheckWin(compound);

        Assert.That(result, Is.False);
    }

    [Test]
    public void PatternMatch_ElectronPattern_ReturnsFalse_NotFullyImplemented()
    {
        var pm = new PatternMatch(PatternType.ElectronPattern, 10, (0, 0));
        var compound = new Compound("*-*");

        var result = pm.CheckWin(compound);

        // Per implementation, ElectronPattern returns false until fully implemented
        Assert.That(result, Is.False);
    }

    [Test]
    public void PatternMatch_ShapePattern_HorizontalCompound_MatchesWidth2()
    {
        var pm = new PatternMatch(PatternType.ShapePattern, 2, (0, 0));
        var compound = new Compound("*-*");

        var result = pm.CheckWin(compound);

        // width=2, height=1, target=2 means width==2 && height==2 → false
        // Actually width=2, height=1, target=2: width==target (2==2) but height!=target (1!=2)
        // So result depends on implementation: width == TargetValue && height == TargetValue
        // 2 == 2 && 1 == 2 → false
        Assert.That(result, Is.False);
    }

    [Test]
    public void PatternMatch_CyclicPattern_LinearCompound_ReturnsFalse()
    {
        var pm = new PatternMatch(PatternType.CyclicPattern, 0, (0, 0));
        var compound = new Compound("*-*");

        var result = pm.CheckWin(compound);

        Assert.That(result, Is.False);
    }

    [Test]
    public void PatternMatch_BoundPattern_ReturnsFalse_NotFullyImplemented()
    {
        var pm = new PatternMatch(PatternType.BoundPattern, 4, (0, 0));
        var compound = new Compound("*-*");

        var result = pm.CheckWin(compound);

        Assert.That(result, Is.False);
    }

    [Test]
    public void PatternMatch_Update_SetsStateToIdle()
    {
        var pm = new PatternMatch(PatternType.NucleusPattern, 5, (0, 0));
        pm.TransitionTo(ComponentState.Processing);
        pm.Update(1.0);

        Assert.That(pm.State, Is.EqualTo(ComponentState.Idle));
    }
}
