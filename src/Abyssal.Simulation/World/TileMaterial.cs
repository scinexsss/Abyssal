namespace Abyssal.Simulation.World;

public enum MaterialPhase
{
    Solid,
    Liquid,
    Gas,
}

/// <summary>
/// A substance that tiles can contain. Solids and liquids have a fixed density, so their mass
/// sets the volume they fill. A gas has a molar mass instead and spreads into the space left over.
/// </summary>
public sealed record TileMaterial
{
    /// <summary>Compact index used in tile storage. Zero means "no material".</summary>
    public required byte Index { get; init; }

    /// <summary>Stable name used in data files.</summary>
    public required string Id { get; init; }

    public required string Name { get; init; }

    public required MaterialPhase Phase { get; init; }

    /// <summary>Kilograms per cubic meter. Solids and liquids only.</summary>
    public float Density { get; init; }

    /// <summary>Kilograms per mole. Gases only.</summary>
    public float MolarMass { get; init; }

    /// <summary>Share of the tile that one placed block fills, from 0 to 1. Solids only.</summary>
    public float PlacedFraction { get; init; }

    /// <summary>Whether it is built as part of hulls, floors and walls. Solids only.</summary>
    public bool IsStructural { get; init; }

    /// <summary>Display color as an HTML hex code. The simulation does not interpret it.</summary>
    public required string Color { get; init; }

    /// <summary>
    /// Color of the light it gives off as an HTML hex code, or null if it gives none. The simulation
    /// does not interpret it.
    /// </summary>
    public string? Light { get; init; }
}
