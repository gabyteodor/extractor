// File: EnhancerTests.cs
// Purpose: Unit tests for the Electron Enhancer (EH) component.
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
        var eh = new EnhancerComponent((0, 0));
        Assert.That(eh.TypeId, Is.EqualTo("EH"));
    }

    [Test]
    public void Enhancer_Tier_IsTen()
    {
        var eh = new EnhancerComponent((0, 0));
        Assert.That(eh.Tier, Is.EqualTo(10));
    }

    [Test]
    public void Transform_AddsOneElectronToTop()
    {
        var result = EnhancerComponent.Transform(new Atom(1, 0, 0, 0, 5));

        Assert.That(result.Top, Is.EqualTo(2));
    }

    [Test]
    public void Transform_KeepsOtherAreasAndNucleus()
    {
        var result = EnhancerComponent.Transform(new Atom(1, 2, 3, 4, 7));

        Assert.That(result.Top, Is.EqualTo(2));
        Assert.That(result.Right, Is.EqualTo(2));
        Assert.That(result.Bottom, Is.EqualTo(3));
        Assert.That(result.Left, Is.EqualTo(4));
        Assert.That(result.NucleusNumber, Is.EqualTo(7));
    }

    [Test]
    public void Transform_CapsTopAtFour()
    {
        var result = EnhancerComponent.Transform(new Atom(4, 1, 0, 2, 3));

        Assert.That(result.Top, Is.EqualTo(4));
        Assert.That(result.Right, Is.EqualTo(1));
        Assert.That(result.Left, Is.EqualTo(2));
    }

    [Test]
    public void EnqueueInput_TenIdenticalAtoms_ProducesEnhancedOutput()
    {
        var eh = new EnhancerComponent((0, 0));
        for (var i = 0; i < EnhancerComponent.RequiredInputUnits; i++)
            eh.EnqueueInput(new Atom(2, 1, 0, 3, 9));
        eh.Update(0);

        Assert.That(eh.TryTakeOutput(out var output), Is.True);
        var atom = output!.Atoms[0].Atom;
        Assert.That(atom.Top, Is.EqualTo(3));
        Assert.That(atom.Right, Is.EqualTo(1));
        Assert.That(atom.Bottom, Is.EqualTo(0));
        Assert.That(atom.Left, Is.EqualTo(3));
        Assert.That(atom.NucleusNumber, Is.EqualTo(9));
        Assert.That(eh.LastTransformed, Is.Not.Null);
    }

    [Test]
    public void EnqueueInput_NineAtoms_ProducesNoOutput()
    {
        var eh = new EnhancerComponent((0, 0));
        for (var i = 0; i < EnhancerComponent.RequiredInputUnits - 1; i++)
            eh.EnqueueInput(new Atom(1, 0, 0, 0, 5));
        eh.Update(0);

        Assert.That(eh.TryTakeOutput(out _), Is.False);
        Assert.That(eh.InputCount, Is.EqualTo(EnhancerComponent.RequiredInputUnits - 1));
    }

    [Test]
    public void EnqueueInput_MixedAtoms_ReplaceTemplateAndNeverCompleteBatch()
    {
        var eh = new EnhancerComponent((0, 0));
        for (var i = 0; i < 30; i++)
            eh.EnqueueInput(new Atom(i % 2 == 0 ? 1 : 2, 0, 0, 0, 5));

        Assert.That(eh.TryTakeOutput(out _), Is.False);
        Assert.That(eh.TemplateCount, Is.LessThan(EnhancerComponent.RequiredInputUnits));
    }

    [Test]
    public void EnqueueInput_NonMatchingAtom_ReplacesTemplate()
    {
        var eh = new EnhancerComponent((0, 0));
        eh.EnqueueInput(new Atom(1, 0, 0, 0, 5));
        eh.EnqueueInput(new Atom(2, 0, 0, 0, 5));
        eh.EnqueueInput(new Atom(2, 0, 0, 0, 5));

        Assert.That(eh.TemplateAtom, Is.Not.Null);
        Assert.That(eh.TemplateAtom!.Top, Is.EqualTo(2));
        Assert.That(eh.TemplateCount, Is.EqualTo(2));
    }

    [Test]
    public void Template_ExposedAsCompoundPreview()
    {
        var eh = new EnhancerComponent((0, 0));
        Assert.That(eh.Template, Is.Null);

        eh.EnqueueInput(new Atom(3, 1, 0, 2, 7));

        Assert.That(eh.Template, Is.Not.Null);
        Assert.That(eh.Template!.Atoms[0].Atom.Top, Is.EqualTo(3));
        Assert.That(eh.Template!.Atoms[0].Atom.NucleusNumber, Is.EqualTo(7));
    }

    [Test]
    public void EnqueueInput_SameElementDifferentElectrons_WaitsForTenIdentical()
    {
        var eh = new EnhancerComponent((0, 0));
        for (var i = 0; i < EnhancerComponent.RequiredInputUnits; i++)
            eh.EnqueueInput(new Atom(i % 2 == 0 ? 1 : 2, 0, 0, 0, 5));
        eh.Update(0);

        Assert.That(eh.TryTakeOutput(out _), Is.False);
    }

    [Test]
    public void EnqueueInput_NonMatchingPrefix_StartsNewBatch()
    {
        var eh = new EnhancerComponent((0, 0));
        eh.EnqueueInput(new Atom(1, 0, 0, 0, 5));
        for (var i = 0; i < EnhancerComponent.RequiredInputUnits; i++)
            eh.EnqueueInput(new Atom(2, 0, 0, 0, 5));

        Assert.That(eh.TryTakeOutput(out var output), Is.True);
        Assert.That(output!.Atoms[0].Atom.Top, Is.EqualTo(3));
    }

    [Test]
    public void EnqueueInput_TwentyAtoms_ProducesTwoOutputs()
    {
        var eh = new EnhancerComponent((0, 0));
        for (var i = 0; i < 20; i++)
            eh.EnqueueInput(new Atom(0, 0, 0, 0, 3));

        Assert.That(eh.TryTakeOutput(out _), Is.True);
        Assert.That(eh.TryTakeOutput(out _), Is.True);
        Assert.That(eh.TryTakeOutput(out _), Is.False);
    }

    [Test]
    public void TryTakeOutput_WhenEmpty_ReturnsFalse()
    {
        var eh = new EnhancerComponent((0, 0));

        Assert.That(eh.TryTakeOutput(out var output), Is.False);
        Assert.That(output, Is.Null);
    }
}
