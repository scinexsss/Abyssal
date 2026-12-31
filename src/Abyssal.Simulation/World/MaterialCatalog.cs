using System.Collections.Generic;
using System.IO;
using Abyssal.Simulation.Data;

namespace Abyssal.Simulation.World;

/// <summary>Every material in the game, loaded from data and looked up by index or id.</summary>
public sealed class MaterialCatalog
{
    private readonly Material[] _materials;
    private readonly Dictionary<string, Material> _byId = [];

    private MaterialCatalog(Material[] materials)
    {
        _materials = materials;
        foreach (var material in materials)
        {
            if (!_byId.TryAdd(material.Id, material))
            {
                throw new InvalidDataException($"Material '{material.Id}' is defined twice.");
            }
        }
    }

    public IReadOnlyList<Material> All => _materials;

    /// <summary>Looks up the index held in tile storage. Indexes start at 1.</summary>
    public Material this[byte index] => _materials[index - 1];

    public Material this[string id] =>
        _byId.TryGetValue(id, out var material)
            ? material
            : throw new KeyNotFoundException($"There is no material with the id '{id}'.");

    /// <summary>Loads the game's own materials.</summary>
    public static MaterialCatalog Load() =>
        Parse(DataFile.ReadEmbedded(typeof(MaterialCatalog).Assembly, "materials.json"));

    public static MaterialCatalog Parse(string json)
    {
        var entries = DataFile.Parse<CatalogFile>(json).Materials;
        if (entries.Length > byte.MaxValue)
        {
            throw new InvalidDataException($"At most {byte.MaxValue} materials are supported.");
        }

        var materials = new Material[entries.Length];
        for (var i = 0; i < entries.Length; i++)
        {
            materials[i] = entries[i].ToMaterial((byte)(i + 1));
        }

        return new MaterialCatalog(materials);
    }

    private sealed record CatalogFile
    {
        public required MaterialEntry[] Materials { get; init; }
    }

    private sealed record MaterialEntry
    {
        public required string Id { get; init; }
        public required string Name { get; init; }
        public required MaterialPhase Phase { get; init; }
        public required string Color { get; init; }
        public float? Density { get; init; }
        public float? MolarMass { get; init; }
        public float? PlacedFraction { get; init; }

        public Material ToMaterial(byte index)
        {
            var isGas = Phase == MaterialPhase.Gas;
            var isSolid = Phase == MaterialPhase.Solid;
            Require(isGas ? Density is null : Density > 0, "density", "solids and liquids only, above 0");
            Require(isGas ? MolarMass > 0 : MolarMass is null, "molarMass", "gases only, above 0");
            Require(
                isSolid ? PlacedFraction is > 0 and <= 1 : PlacedFraction is null,
                "placedFraction",
                "solids only, above 0 and at most 1");

            return new Material
            {
                Index = index,
                Id = Id,
                Name = Name,
                Phase = Phase,
                Color = Color,
                Density = Density ?? 0,
                MolarMass = MolarMass ?? 0,
                PlacedFraction = PlacedFraction ?? 0,
            };
        }

        private void Require(bool valid, string field, string rule)
        {
            if (!valid)
            {
                throw new InvalidDataException($"Material '{Id}' has an invalid {field} ({rule}).");
            }
        }
    }
}
