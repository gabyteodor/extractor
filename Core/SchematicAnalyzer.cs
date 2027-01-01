// File: SchematicAnalyzer.cs
// Purpose: Derives schematic requirements, output text and per-use component cost.
// Spec: Section 10.2-10.3 - Schematix analysis
// Part of: Elemental Synthesis - Game Specification

using System;
using System.Collections.Generic;
using System.Linq;

namespace ElementalSynthesis.Core;

/// <summary>The derived, non-layout data of a schematic.</summary>
/// <param name="InputRequirements">Atom shapes supplied from outside the arrangement.</param>
/// <param name="OutputDescription">A human-readable description of what the arrangement produces.</param>
/// <param name="ComponentCost">Money charged each time the schematic is used.</param>
public sealed record SchematicAnalysis(
    IReadOnlyList<AtomRequirement> InputRequirements,
    string OutputDescription,
    double ComponentCost);

/// <summary>
/// Analyzes a schematic arrangement. The analysis is deterministic and uses
/// only the configured component templates and the connections between them.
/// </summary>
public static class SchematicAnalyzer
{
    private static readonly HashSet<string> MatterProducers = new(StringComparer.OrdinalIgnoreCase)
    {
        "EE", "CS", "AP"
    };

    /// <summary>
    /// Analyzes a component arrangement and its connections.
    /// </summary>
    /// <param name="components">Configured templates and their offsets.</param>
    /// <param name="connectors">Connections between the templates.</param>
    /// <returns>The derived requirements, output description and component cost.</returns>
    public static SchematicAnalysis Analyze(
        IReadOnlyList<BlueprintComponent> components,
        IReadOnlyList<BlueprintConnector> connectors)
    {
        ArgumentNullException.ThrowIfNull(components);
        ArgumentNullException.ThrowIfNull(connectors);

        return new SchematicAnalysis(
            InferInputRequirements(components, connectors),
            DescribeOutput(components),
            CalculateComponentCost(components));
    }

    /// <summary>
    /// Calculates the per-use component cost. Each component starts at the
    /// normal first-instance price for its type and each additional component of
    /// the same type adds the normal instance increment. Components above level
    /// one add one instance increment per extra level. Electron Emitters use
    /// their upgrade level; other components use their tier.
    /// </summary>
    /// <param name="components">The schematic's component templates.</param>
    /// <returns>The component cost charged on every use.</returns>
    public static double CalculateComponentCost(IReadOnlyList<BlueprintComponent> components)
    {
        ArgumentNullException.ThrowIfNull(components);

        var counts = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        var total = 0d;
        foreach (var component in components)
        {
            var template = component.Template;
            var typeId = template.TypeId;
            var index = counts.TryGetValue(typeId, out var existing) ? existing : 0;
            var unit = ComponentCostCalculator.CalculateCost(typeId, index);
            var level = GetLevel(template);
            total += unit + Math.Max(0, level - 1) * ComponentCostCalculator.GetInstanceIncrement(typeId);
            counts[typeId] = index + 1;
        }

        return double.IsFinite(total) ? Math.Max(0, total) : 0;
    }

    /// <summary>
    /// Infers external atom inputs from components that accept matter but have
    /// no incoming connector. Sources (EE, CS and AP) are never requirements.
    /// Filters that name a nucleus use that nucleus; all other matter inputs use
    /// a generic nucleus #1 atom with no electrons.
    /// </summary>
    /// <param name="components">The schematic's component templates.</param>
    /// <param name="connectors">The schematic's connections.</param>
    /// <returns>The merged atom requirements.</returns>
    public static IReadOnlyList<AtomRequirement> InferInputRequirements(
        IReadOnlyList<BlueprintComponent> components,
        IReadOnlyList<BlueprintConnector> connectors)
    {
        ArgumentNullException.ThrowIfNull(components);
        ArgumentNullException.ThrowIfNull(connectors);

        var connectedTargets = connectors
            .Select(connector => (connector.ToOffsetX, connector.ToOffsetY))
            .ToHashSet();

        var requirements = new Dictionary<(int Nucleus, int Top, int Right, int Bottom, int Left), int>();
        foreach (var component in components)
        {
            var template = component.Template;
            if (MatterProducers.Contains(template.TypeId)) continue;
            if (connectedTargets.Contains((component.OffsetX, component.OffsetY))) continue;
            if (template.Inputs.Top + template.Inputs.Right + template.Inputs.Bottom + template.Inputs.Left == 0)
                continue;

            var requirement = RequirementFor(template);
            var key = (requirement.NucleusNumber, requirement.Top, requirement.Right,
                requirement.Bottom, requirement.Left);
            requirements[key] = requirements.TryGetValue(key, out var count) ? count + 1 : 1;
        }

        return requirements
            .OrderBy(entry => entry.Key.Nucleus)
            .ThenBy(entry => entry.Key.Top)
            .ThenBy(entry => entry.Key.Right)
            .ThenBy(entry => entry.Key.Bottom)
            .ThenBy(entry => entry.Key.Left)
            .Select(entry => new AtomRequirement(
                entry.Key.Nucleus, entry.Key.Top, entry.Key.Right, entry.Key.Bottom, entry.Key.Left,
                entry.Value))
            .ToArray();
    }

    /// <summary>
    /// Describes the arrangement's output using its sources and its most
    /// significant processing components. The text is deterministic.
    /// </summary>
    /// <param name="components">The schematic's component templates.</param>
    /// <returns>A short description of what the arrangement produces.</returns>
    public static string DescribeOutput(IReadOnlyList<BlueprintComponent> components)
    {
        ArgumentNullException.ThrowIfNull(components);
        if (components.Count == 0) return "No output";

        var templates = components.Select(component => component.Template).ToArray();
        var sourceNames = SourceNames(templates);
        var sourceText = sourceNames.Count == 0 ? "external inputs" : string.Join(" + ", sourceNames);

        var accelerator = templates.OfType<AtomProducer>().FirstOrDefault();
        if (accelerator is not null)
        {
            var nucleus = templates.OfType<CoreStabilizer>().Select(stabilizer => stabilizer.ElementType)
                .DefaultIfEmpty(1).Max();
            var charge = templates.OfType<ElectronEmitter>().Select(emitter => emitter.UpgradeLevel)
                .DefaultIfEmpty(0).Max();
            var chargeText = charge > 0 ? $", electron charge {charge}" : string.Empty;
            return $"Produces atoms (nucleus {nucleus}{chargeText}) from {sourceText} inputs";
        }

        if (templates.Any(component => component is PatternMatch))
            return $"Produces and classifies compounds with Pattern Match from {sourceText} inputs";

        if (templates.Any(component => component is AtomicFuser or CompoundFuser))
            return $"Produces fused compounds from {sourceText} inputs";

        if (templates.Any(component => component is AtomAcceleratorComponent or AtomColliderComponent
                or EnhancerComponent))
            return $"Processes atoms with {JoinTypeNames(templates, "AA", "AC", "EH")} from {sourceText} inputs";

        if (templates.OfType<MatterContainer>().Any())
            return $"Stores produced matter in {templates.OfType<MatterContainer>().Count()} container(s) from {sourceText} inputs";

        if (templates.Any(component => component is CompoundFilterComponent or CompoundEnhancer
                or LinkEnhancer or CompoundEnricher or CompoundSplitter))
            return $"Processes compounds with {JoinTypeNames(templates, "CNF", "CLF", "CCF", "CBF", "CSF", "IF", "CH", "LE", "CE", "CSP")} from {sourceText} inputs";

        if (templates.Any(component => component is ElectronFilterComponent or NucleusFilterComponent
                or RotatorComponent or MirrorComponent or ReverserComponent or SplitterComponent))
            return $"Processes matter with {JoinTypeNames(templates, "EF", "NF", "ROT", "MIR", "REV", "SPL")} from {sourceText} inputs";

        return $"Produces matter from {sourceText} inputs";
    }

    private static AtomRequirement RequirementFor(Component template)
    {
        return template switch
        {
            NucleusFilterComponent filter when string.Equals(filter.Mode, "exact", StringComparison.OrdinalIgnoreCase) =>
                new AtomRequirement(filter.Value),
            NucleusFilterComponent => new AtomRequirement(1),
            CompoundNumberFilter filter when string.Equals(filter.Mode, "exact", StringComparison.OrdinalIgnoreCase) =>
                new AtomRequirement(filter.Value),
            CompoundNumberFilter => new AtomRequirement(1),
            ElectronFilterComponent filter => new AtomRequirement(
                1,
                ExactValue(filter.TopMode, filter.TopValue),
                ExactValue(filter.RightMode, filter.RightValue),
                ExactValue(filter.BottomMode, filter.BottomValue),
                ExactValue(filter.LeftMode, filter.LeftValue)),
            _ => new AtomRequirement(1)
        };
    }

    private static int ExactValue(string mode, int value) =>
        string.Equals(mode, "exact", StringComparison.OrdinalIgnoreCase) ? Math.Clamp(value, 0, 4) : 0;

    private static int GetLevel(Component component) => component switch
    {
        ElectronEmitter emitter => Math.Max(1, emitter.UpgradeLevel),
        _ => Math.Max(1, component.Tier)
    };

    private static IReadOnlyList<string> SourceNames(IEnumerable<Component> templates) =>
        templates
            .Where(component => component is ElectronEmitter or CoreStabilizer or AtomProducer)
            .Select(component => component.TypeId)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .OrderBy(typeId => typeId, StringComparer.OrdinalIgnoreCase)
            .ToArray();

    private static string JoinTypeNames(IEnumerable<Component> templates, params string[] typeIds)
    {
        var present = typeIds
            .Where(typeId => templates.Any(component =>
                string.Equals(component.TypeId, typeId, StringComparison.OrdinalIgnoreCase)))
            .ToArray();
        return present.Length == 0 ? "processing components" : string.Join(" + ", present);
    }
}
