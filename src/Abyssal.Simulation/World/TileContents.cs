using System;
using System.Runtime.CompilerServices;

namespace Abyssal.Simulation.World;

/// <summary>
/// What one tile holds: up to <see cref="MaxParts"/> materials and the mass of each. It is a small
/// value type with no references, so a chunk stores its tiles in one contiguous array.
/// Mass is stored, and percentages and pressure are derived from it, because mass is what
/// the simulation has to conserve.
/// </summary>
public struct TileContents
{
    public const int MaxParts = 4;

    private Masses _masses;
    private Indexes _materials;
    private byte _count;

    /// <summary>How many different materials are in the tile.</summary>
    public readonly int Count => _count;

    public readonly TilePart this[int part]
    {
        get
        {
            ArgumentOutOfRangeException.ThrowIfGreaterThanOrEqual((uint)part, _count, nameof(part));
            return new TilePart(_materials[part], _masses[part]);
        }
    }

    public readonly float MassOf(TileMaterial material)
    {
        var part = Find(material.Index);
        return part < 0 ? 0 : _masses[part];
    }

    /// <summary>Total kilograms of every material in the tile.</summary>
    public readonly float TotalMass()
    {
        var total = 0f;
        for (var i = 0; i < _count; i++)
        {
            total += _masses[i];
        }

        return total;
    }

    /// <summary>Share of the tile, from 0 to 1, filled by its solids or its liquids.</summary>
    public readonly float FractionOf(MaterialPhase phase, MaterialCatalog materials)
    {
        if (phase == MaterialPhase.Gas)
        {
            throw new ArgumentException("A gas has no volume of its own. It fills the open space.", nameof(phase));
        }

        var fraction = 0f;
        for (var i = 0; i < _count; i++)
        {
            var material = materials[_materials[i]];
            if (material.Phase == phase)
            {
                // A tile is one cubic meter, so its volume in cubic meters is also its share of the tile.
                fraction += _masses[i] / material.Density;
            }
        }

        return fraction;
    }

    /// <summary>Share of the tile, from 0 to 1, that is left for gas.</summary>
    public readonly float OpenFraction(MaterialCatalog materials) =>
        MathF.Max(0, 1 - FractionOf(MaterialPhase.Solid, materials) - FractionOf(MaterialPhase.Liquid, materials));

    /// <summary>
    /// Whether someone here stands in gas instead of floating. A tile without gas is not dry even
    /// when it is empty, because water would rush in.
    /// </summary>
    public readonly bool IsDry(MaterialCatalog materials) =>
        Main(MaterialPhase.Gas, materials) is not null && FractionOf(MaterialPhase.Liquid, materials) < 0.5f;

    /// <summary>
    /// The material of one phase with the most mass, or null if the tile has none of that phase.
    /// </summary>
    public readonly TileMaterial? Main(MaterialPhase phase, MaterialCatalog materials)
    {
        TileMaterial? main = null;
        var mainMass = 0f;
        for (var i = 0; i < _count; i++)
        {
            var material = materials[_materials[i]];
            if (material.Phase == phase && _masses[i] > mainMass)
            {
                main = material;
                mainMass = _masses[i];
            }
        }

        return main;
    }

    /// <summary>
    /// Adds mass, merging it with any of the same material already present. Returns false, and
    /// changes nothing, if the tile already holds <see cref="MaxParts"/> other materials.
    /// </summary>
    public bool TryAdd(TileMaterial material, float kilograms)
    {
        if (!float.IsFinite(kilograms) || kilograms <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(kilograms), kilograms, "Mass must be above zero.");
        }

        var part = Find(material.Index);
        if (part >= 0)
        {
            _masses[part] += kilograms;
            return true;
        }

        if (_count == MaxParts)
        {
            return false;
        }

        _materials[_count] = material.Index;
        _masses[_count] = kilograms;
        _count++;
        return true;
    }

    /// <summary>A copy with the given mass of one material, whatever it held of it before.</summary>
    public readonly TileContents With(TileMaterial material, float kilograms)
    {
        var copy = default(TileContents);
        for (var i = 0; i < _count; i++)
        {
            if (_materials[i] != material.Index)
            {
                copy._materials[copy._count] = _materials[i];
                copy._masses[copy._count++] = _masses[i];
            }
        }

        if (kilograms > 0 && !copy.TryAdd(material, kilograms))
        {
            throw new InvalidOperationException($"The tile has no room for {material.Name}.");
        }

        return copy;
    }

    private readonly int Find(byte materialIndex)
    {
        for (var i = 0; i < _count; i++)
        {
            if (_materials[i] == materialIndex)
            {
                return i;
            }
        }

        return -1;
    }

    [InlineArray(MaxParts)]
    private struct Masses
    {
        private float _first;
    }

    [InlineArray(MaxParts)]
    private struct Indexes
    {
        private byte _first;
    }
}

/// <summary>One material inside a tile and its mass in kilograms.</summary>
public readonly record struct TilePart(byte MaterialIndex, float Mass);
