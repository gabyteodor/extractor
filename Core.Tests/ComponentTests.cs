// File: ComponentTests.cs
// Purpose: Unit tests for the Component base class and state machine.
// Spec: Section 4.1 - Component Anatomy
// Part of: Elemental Synthesis - Game Specification

using NUnit.Framework;
using ElementalSynthesis.Core;

namespace ElementalSynthesis.Core.Tests;

[TestFixture]
public class ComponentTests
{
    [Test]
    public void Component_Constructor_SetsProperties()
    {
        var component = new Component("EE", 1, (5, 10), 90, (1, 0, 0, 0), (0, 1, 1, 1));

        Assert.That(component.TypeId, Is.EqualTo("EE"));
        Assert.That(component.Tier, Is.EqualTo(1));
        Assert.That(component.Position.X, Is.EqualTo(5));
        Assert.That(component.Position.Y, Is.EqualTo(10));
        Assert.That(component.Rotation, Is.EqualTo(90));
        Assert.That(component.State, Is.EqualTo(ComponentState.Idle));
    }

    [Test]
    public void Component_RotateClockwise_IncrementsRotationBy90()
    {
        var component = new Component("EE", 1, (0, 0), 0, (0, 0, 0, 0), (0, 0, 0, 0));

        component.RotateClockwise();

        Assert.That(component.Rotation, Is.EqualTo(90));
    }

    [Test]
    public void Component_RotateClockwise_From270_WrapsTo0()
    {
        var component = new Component("EE", 1, (0, 0), 270, (0, 0, 0, 0), (0, 0, 0, 0));

        component.RotateClockwise();

        Assert.That(component.Rotation, Is.EqualTo(0));
    }

    [Test]
    public void Component_RotateCounterClockwise_DecrementsRotationBy90()
    {
        var component = new Component("EE", 1, (0, 0), 90, (0, 0, 0, 0), (0, 0, 0, 0));

        component.RotateCounterClockwise();

        Assert.That(component.Rotation, Is.EqualTo(0));
    }

    [Test]
    public void Component_RotateCounterClockwise_From0_WrapsTo270()
    {
        var component = new Component("EE", 1, (0, 0), 0, (0, 0, 0, 0), (0, 0, 0, 0));

        component.RotateCounterClockwise();

        Assert.That(component.Rotation, Is.EqualTo(270));
    }

    [Test]
    public void Component_CanAcceptInput_TrueWhenInputGreaterThanZero()
    {
        var component = new Component("EE", 1, (0, 0), 0, (1, 0, 0, 0), (0, 0, 0, 0));

        Assert.That(component.CanAcceptInput("Top"), Is.True);
        Assert.That(component.CanAcceptInput("Right"), Is.False);
    }

    [Test]
    public void Component_CanOutput_TrueWhenOutputGreaterThanZero()
    {
        var component = new Component("EE", 1, (0, 0), 0, (0, 0, 0, 0), (0, 1, 0, 0));

        Assert.That(component.CanOutput("Right"), Is.True);
        Assert.That(component.CanOutput("Top"), Is.False);
    }

    [Test]
    public void Component_TransitionTo_ChangesState()
    {
        var component = new Component("EE", 1, (0, 0), 0, (0, 0, 0, 0), (0, 0, 0, 0));

        component.TransitionTo(ComponentState.Processing);

        Assert.That(component.State, Is.EqualTo(ComponentState.Processing));
    }

    [Test]
    public void Component_AllStateValues_AreDefined()
    {
        Assert.That((int)ComponentState.Idle, Is.EqualTo(0));
        Assert.That((int)ComponentState.Processing, Is.EqualTo(1));
        Assert.That((int)ComponentState.WaitingInput, Is.EqualTo(2));
        Assert.That((int)ComponentState.WaitingOutput, Is.EqualTo(3));
        Assert.That((int)ComponentState.Error, Is.EqualTo(4));
    }
}
