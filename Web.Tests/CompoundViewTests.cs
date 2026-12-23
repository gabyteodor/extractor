// File: CompoundViewTests.cs
// Purpose: Verifies the reusable visual component for atoms and compounds.
// Part of: Elemental Synthesis - Game Specification

using ElementalSynthesis.Core;
using ElementalSynthesis.Web.Components;
using ElementalSynthesis.Web.Services;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.JSInterop;
using NUnit.Framework;

namespace ElementalSynthesis.Web.Tests;

[TestFixture]
public class CompoundViewTests
{
    [Test]
    public async Task CompoundView_SingleAtom_RendersNucleusAndAllElectronCounts()
    {
        var compound = new Compound(new Atom(1, 2, 3, 4, 17));

        var html = await RenderCompound(compound);

        Assert.That(html, Does.Contain(">17</span>"));
        Assert.That(html, Does.Match("class=\"atom-electron atom-electron-top\"[^>]*>1</span>"));
        Assert.That(html, Does.Match("class=\"atom-electron atom-electron-right\"[^>]*>2</span>"));
        Assert.That(html, Does.Match("class=\"atom-electron atom-electron-bottom\"[^>]*>3</span>"));
        Assert.That(html, Does.Match("class=\"atom-electron atom-electron-left\"[^>]*>4</span>"));
        Assert.That(html, Does.Contain("Atom 17. Electrons: 1 top, 2 right, 3 bottom, 4 left."));
        Assert.That(html, Does.Contain("Compound with 1 atom and 0 bonds."));
        Assert.That(html, Does.Not.Contain("class=\"compound-bond "));
    }

    [Test]
    public async Task CompoundView_SingleAtomWithEmptySides_HidesZeroesByDefault()
    {
        var compound = new Compound(new Atom(0, 0, 0, 0, 1));

        var html = await RenderCompound(compound);

        Assert.That(html, Does.Not.Contain("atom-electron-top"));
        Assert.That(html, Does.Not.Contain("atom-electron-right"));
        Assert.That(html, Does.Not.Contain("atom-electron-bottom"));
        Assert.That(html, Does.Not.Contain("atom-electron-left"));
    }

    [Test]
    public async Task CompoundView_SingleAtomWithEmptySides_ShowZeroElectrons_RendersZeroes()
    {
        var compound = new Compound(new Atom(0, 0, 0, 0, 1));

        var html = await RenderCompound(compound, showZeroElectrons: true);

        Assert.That(html, Does.Match("class=\"atom-electron atom-electron-top\"[^>]*>0</span>"));
        Assert.That(html, Does.Match("class=\"atom-electron atom-electron-right\"[^>]*>0</span>"));
        Assert.That(html, Does.Match("class=\"atom-electron atom-electron-bottom\"[^>]*>0</span>"));
        Assert.That(html, Does.Match("class=\"atom-electron atom-electron-left\"[^>]*>0</span>"));
    }

    [Test]
    public async Task CompoundView_OffsetAtoms_NormalizesPositionsAndRendersBond()
    {
        var compound = new Compound("*-*");
        compound.Atoms.Add(new PositionedAtom(new Atom(1, 2, 0, 0, 7), -2, 3));
        compound.Atoms.Add(new PositionedAtom(new Atom(0, 0, 3, 2, 12), -1, 3));
        compound.Bonds.Add(new CompoundBond((-2, 3), (-1, 3)));

        var html = await RenderCompound(compound);

        Assert.That(html, Does.Contain("Compound with 2 atoms and 1 bond."));
        Assert.That(html, Does.Contain("grid-column: 1; grid-row: 1;"));
        Assert.That(html, Does.Contain("grid-column: 3; grid-row: 1;"));
        Assert.That(html, Does.Contain("compound-bond compound-bond-horizontal"));
        Assert.That(html, Does.Contain("grid-column: 2; grid-row: 1;"));
        Assert.That(html, Does.Contain(">7</span>"));
        Assert.That(html, Does.Contain(">12</span>"));
    }

    [Test]
    public async Task CompoundView_VerticalBond_RendersVerticalConnector()
    {
        var compound = new Compound("| |");
        compound.Atoms.Add(new PositionedAtom(new Atom(1, 0, 2, 0, 4), 0, 0));
        compound.Atoms.Add(new PositionedAtom(new Atom(2, 0, 1, 0, 9), 0, 1));
        compound.Bonds.Add(new CompoundBond((0, 0), (0, 1)));

        var html = await RenderCompound(compound);

        Assert.That(html, Does.Contain("compound-bond compound-bond-vertical"));
        Assert.That(html, Does.Contain("grid-column: 1; grid-row: 2;"));
        Assert.That(html, Does.Contain("grid-template-rows: var(--atom-size) var(--compound-bond-length) var(--atom-size)"));
        // Coordinates are Y-up: the atom at y=1 must render above the atom at y=0.
        Assert.That(html, Does.Match("grid-row: 1;\" role=\"img\" aria-label=\"Atom 9"));
        Assert.That(html, Does.Match("grid-row: 3;\" role=\"img\" aria-label=\"Atom 4"));
    }

    [Test]
    public async Task CompoundView_SingleAtom_CopyButtonExposesAtomNotation()
    {
        var compound = new Compound(new Atom(1, 2, 3, 4, 17));

        var html = await RenderCompound(compound);

        Assert.That(html, Does.Contain("data-notation=\"17[1,2,3,4]\""));
        Assert.That(html, Does.Contain("Copy compound notation"));
    }

    [Test]
    public async Task CompoundView_MultiAtom_CopyButtonExposesFormalNotation()
    {
        var compound = new Compound("*-*");
        compound.Atoms.Add(new PositionedAtom(new Atom(1, 1, 1, 1, 7), 0, 0));
        compound.Atoms.Add(new PositionedAtom(new Atom(0, 0, 3, 2, 12), 1, 0));
        compound.Bonds.Add(new CompoundBond((0, 0), (1, 0), 1));

        var html = await RenderCompound(compound);

        Assert.That(html, Does.Contain("data-notation="));
        Assert.That(html, Does.Contain("(0,0) 7 156"));
        Assert.That(html, Does.Contain("(1,0) 12 17"));
        Assert.That(html, Does.Contain("(1,2)"));
    }

    [Test]
    public async Task CompoundView_RendersEnlargeButton_WithoutStartingEnlarged()
    {
        var compound = new Compound(new Atom(1, 2, 3, 4, 17));

        var html = await RenderCompound(compound);

        Assert.Multiple(() =>
        {
            Assert.That(html, Does.Contain("Enlarge compound preview"));
            Assert.That(html, Does.Contain("compound-enlarge"));
            Assert.That(html, Does.Not.Contain("compound-preview-enlarged"));
            // Zoom levels belong to the enlarged popup only.
            Assert.That(html, Does.Not.Contain("compound-zoom"));
        });
    }

    private static Task<string> RenderCompound(Compound compound, bool showZeroElectrons = false) =>
        RenderComponent<CompoundView>(
            new Dictionary<string, object?>
            {
                [nameof(CompoundView.Compound)] = compound
            },
            new GameSettings { ShowZeroElectrons = showZeroElectrons });

    private static async Task<string> RenderComponent<TComponent>(
        Dictionary<string, object?> parameters, GameSettings? settings = null)
        where TComponent : IComponent
    {
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddSingleton<IJSRuntime>(new NoopJsRuntime());
        services.AddSingleton(settings ?? new GameSettings());
        await using var provider = services.BuildServiceProvider();
        await using var renderer = new HtmlRenderer(provider, provider.GetRequiredService<ILoggerFactory>());

        return await renderer.Dispatcher.InvokeAsync(async () =>
        {
            var output = await renderer.RenderComponentAsync<TComponent>(ParameterView.FromDictionary(parameters));
            return output.ToHtmlString();
        });
    }
}
