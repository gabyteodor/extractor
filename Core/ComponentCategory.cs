// File: ComponentCategory.cs
// Purpose: Enumerates the four factory component categories from the spec.
// Spec: Section 4 - Factory Components
// Part of: Elemental Synthesis - Game Specification

namespace ElementalSynthesis.Core;

/// <summary>
/// The four categories factory components are organized into.
/// </summary>
public enum ComponentCategory
{
    /// <summary>
    /// Components that produce electrons, elements or atoms (EE, CS, AP, AA).
    /// </summary>
    Production,

    /// <summary>
    /// Components that route items based on conditions (EF, NF, compound filters).
    /// </summary>
    Filters,

    /// <summary>
    /// Components that add electrons to atoms (EH).
    /// </summary>
    Enhancer,

    /// <summary>
    /// Components that fuse, split or reorient items (FZ, CF, CSP, Rotator, Mirror, Reverser, PM).
    /// </summary>
    Transformation
}
