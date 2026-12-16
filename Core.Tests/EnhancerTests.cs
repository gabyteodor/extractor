// File: EnhancerTests.cs
// Purpose: Unit tests for the Enhancer (EH) component.
// Spec: Section 4.4 - Enhancer Components
// Part of: Elemental Synthesis - Game Specification

using NUnit.Framework;
using ElementalSynthesis.Core;

namespace ElementalSynthesis.Core.Tests;

[TestFixture]
public class EnhancerTests
{
    [Test]
    public void Enhancer_TypeId_IsEH()
    {
        var eh = new Enhancer((0, 0));
        Assert.That(eh.TypeId, Is.EqualTo("EH"));
    }

    [Test]
    public void Enhancer_Tier_IsTen()
    {
        var eh = new Enhancer((0, 0));
        Assert.That(eh.Tier, Is.EqualTo(10));
    }

    [Test]
    public void Enhancer_Default_LevelIsLevel1_NotActive()
    {
        var eh = new Enhancer((0, 0));

        Assert.That(eh.CurrentLevel, Is.EqualTo(EnhancerLevel.Level1));
        Assert.That(eh.IsActive, Is.False);
    }

    [Test]
    public void Enhancer_Activate_Level2_SetsActiveAndLevel()
    {
        var eh = new Enhancer((0, 0));
        var result = eh.Activate(EnhancerLevel.Level2);

        Assert.That(result, Is.EqualTo(EnhancerResult.Success));
        Assert.That(eh.CurrentLevel, Is.EqualTo(EnhancerLevel.Level2));
        Assert.That(eh.IsActive, Is.True);
    }

    [Test]
    public void Enhancer_Activate_AboveMaxLevel_ReturnsMaxLevelReached()
    {
        var eh = new Enhancer((0, 0), EnhancerLevel.Level3);
        var result = eh.Activate(EnhancerLevel.Level4);

        Assert.That(result, Is.EqualTo(EnhancerResult.MaxLevelReached));
    }

    [Test]
    public void Enhancer_Deactivate_SetsInactiveAndLevel1()
    {
        var eh = new Enhancer((0, 0));
        eh.Activate(EnhancerLevel.Level3);
        var result = eh.Deactivate();

        Assert.That(result, Is.EqualTo(EnhancerResult.Success));
        Assert.That(eh.IsActive, Is.False);
        Assert.That(eh.CurrentLevel, Is.EqualTo(EnhancerLevel.Level1));
    }

    [Test]
    public void Enhancer_Process_WhenNotActive_ReturnsFalse()
    {
        var eh = new Enhancer((0, 0));
        var result = eh.Process(1.0);

        Assert.That(result, Is.False);
    }

    [Test]
    public void Enhancer_Process_WhenActive_ReturnsTrue()
    {
        var eh = new Enhancer((0, 0));
        eh.Activate(EnhancerLevel.Level2);
        var result = eh.Process(1.0);

        Assert.That(result, Is.True);
    }
}
