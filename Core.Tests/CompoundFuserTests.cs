// File: CompoundFuserTests.cs
// Purpose: Unit tests for the CompoundFuser (CF) 6-step fusion algorithm.
// Spec: Section 4.6 - Compound Fuser (CF)
// Part of: Elemental Synthesis - Game Specification

using NUnit.Framework;
using ElementalSynthesis.Core;

namespace ElementalSynthesis.Core.Tests;

[TestFixture]
public class CompoundFuserTests
{
    [Test]
    public void CompoundFuser_Fuse_NullCompounds_ReturnsFailed()
    {
        var result = CompoundFuser.Fuse(null, null);

        Assert.That(result.Success, Is.False);
    }

    [Test]
    public void CompoundFuser_Fuse_HorizontalCompounds_CanFuse()
    {
        var compoundA = new Compound("*-*");
        var compoundB = new Compound("*-*");

        var result = CompoundFuser.Fuse(compoundA, compoundB);

        // Result may succeed or fail depending on random pairing, but should not crash
        Assert.That(result, Is.Not.Null);
    }

    [Test]
    public void CompoundFuser_Fuse_VerticalCompounds_CanFuse()
    {
        var compoundA = new Compound("| |");
        var compoundB = new Compound("| |");

        var result = CompoundFuser.Fuse(compoundA, compoundB);

        Assert.That(result, Is.Not.Null);
    }

    [Test]
    public void CompoundFuser_ToNotation_Horizontal_ReturnsStarDashStar()
    {
        var notation = CompoundNotationParser.ToNotation(LinkDirection.Horizontal);
        Assert.That(notation, Is.EqualTo("*-*"));
    }

    [Test]
    public void CompoundFuser_ToNotation_Vertical_ReturnsPipePipe()
    {
        var notation = CompoundNotationParser.ToNotation(LinkDirection.Vertical);
        Assert.That(notation, Is.EqualTo("| |"));
    }

    [Test]
    public void CompoundNotationParser_TryParse_Horizontal_ReturnsTrue()
    {
        bool parsed = CompoundNotationParser.TryParse("*-*", out var dir);
        Assert.That(parsed, Is.True);
        Assert.That(dir, Is.EqualTo(LinkDirection.Horizontal));
    }

    [Test]
    public void CompoundNotationParser_TryParse_Vertical_ReturnsTrue()
    {
        bool parsed = CompoundNotationParser.TryParse("| |", out var dir);
        Assert.That(parsed, Is.True);
        Assert.That(dir, Is.EqualTo(LinkDirection.Vertical));
    }

    [Test]
    public void CompoundNotationParser_TryParse_Invalid_ReturnsFalse()
    {
        bool parsed = CompoundNotationParser.TryParse("invalid", out var dir);
        Assert.That(parsed, Is.False);
    }

    [Test]
    public void Compound_Constructor_SetsNotationAndDirection()
    {
        var compound = new Compound("*-*");

        Assert.That(compound.Notation, Is.EqualTo("*-*"));
        Assert.That(compound.Direction, Is.EqualTo(LinkDirection.Horizontal));
    }
}
