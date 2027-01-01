using System.Collections.Generic;
using System.IO;
using Abyssal.Gameplay.Plants;
using Abyssal.Simulation.Data;

namespace Abyssal.Gameplay.Base;

public enum FixturePlacement
{
    /// <summary>Stands on solid tiles.</summary>
    Floor,

    /// <summary>Hangs on the back wall, so it needs nothing under it.</summary>
    Wall,
}

/// <summary>What the player can do at a fixture.</summary>
public enum FixtureUse
{
    None,
    SuitLocker,
    WaterLock,
    Seat,
}

/// <summary>A kind of machine or furniture. Its size is in tiles.</summary>
public sealed record FixtureDefinition
{
    public required string Id { get; init; }
    public required string Name { get; init; }
    public required int Width { get; init; }
    public required int Height { get; init; }
    public required string Description { get; init; }
    public FixturePlacement Placement { get; init; }
    public FixtureUse Use { get; init; }
    public bool Climbable { get; init; }

    /// <summary>Whether it is glass set into the back wall, so that the ocean shows through it.</summary>
    public bool Window { get; init; }

    // What makes it more than furniture. Each part is worked by the class of the same name.
    public UpkeepDefinition? Upkeep { get; init; }
    public ReactorDefinition? Reactor { get; init; }
    public BatteryDefinition? Battery { get; init; }
    public OxygenSynthesizerDefinition? OxygenSynthesizer { get; init; }
    public PlantDefinition? PlantPot { get; init; }
    public SuitRefillDefinition? SuitRefill { get; init; }
    public CrewSupplyDefinition? CrewSupply { get; init; }
}

/// <summary>Every kind of fixture. The shipped ones are in fixtures.json.</summary>
public sealed class FixtureCatalog
{
    private readonly Dictionary<string, FixtureDefinition> _byId = [];

    private FixtureCatalog(IEnumerable<FixtureDefinition> definitions)
    {
        foreach (var definition in definitions)
        {
            if (definition.Width < 1 || definition.Height < 1)
            {
                throw new InvalidDataException($"Fixture '{definition.Id}' must be at least one tile in size.");
            }

            definition.Upkeep?.Validate(definition.Id);
            definition.Reactor?.Validate(definition.Id);
            definition.Battery?.Validate(definition.Id);
            definition.OxygenSynthesizer?.Validate(definition.Id);
            Definition.Require(definition.PlantPot?.IsValid ?? true, definition.Id, "plantPot");
            definition.SuitRefill?.Validate(definition.Id);
            definition.CrewSupply?.Validate(definition.Id, definition.Width);
            if (!_byId.TryAdd(definition.Id, definition))
            {
                throw new InvalidDataException($"Fixture '{definition.Id}' is defined twice.");
            }
        }
    }

    public IReadOnlyCollection<FixtureDefinition> All => _byId.Values;

    public FixtureDefinition this[string id] =>
        _byId.TryGetValue(id, out var definition)
            ? definition
            : throw new KeyNotFoundException($"There is no fixture with the id '{id}'.");

    public static FixtureCatalog Load() =>
        Parse(DataFile.ReadEmbedded(typeof(FixtureCatalog).Assembly, "fixtures.json"));

    public static FixtureCatalog Parse(string json) => new(DataFile.Parse<CatalogFile>(json).Fixtures);

    private sealed record CatalogFile
    {
        public required FixtureDefinition[] Fixtures { get; init; }
    }
}
