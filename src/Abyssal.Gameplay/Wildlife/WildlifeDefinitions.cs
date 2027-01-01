using System.Collections.Generic;
using System.IO;
using System.Linq;
using Abyssal.Gameplay.Plants;
using Abyssal.Simulation.Data;

namespace Abyssal.Gameplay.Wildlife;

/// <summary>A kind of fish. Distances are in tiles and speeds in tiles per second.</summary>
public sealed record FishSpecies
{
    public required string Id { get; init; }
    public required string Name { get; init; }

    /// <summary>Organic material that one gives.</summary>
    public required double Kilograms { get; init; }

    public required float Length { get; init; }
    public required float Height { get; init; }

    /// <summary>How many live in the world at once.</summary>
    public required int Count { get; init; }

    public required float CruiseSpeed { get; init; }
    public required float FleeSpeed { get; init; }

    /// <summary>How near a swimmer can come before it flees.</summary>
    public required float FleeDistance { get; init; }

    public required float Acceleration { get; init; }
    public required int HighestAboveGround { get; init; }

    /// <summary>Time until another one takes the place of one that was caught.</summary>
    public required double RespawnSeconds { get; init; }

    internal bool IsValid =>
        Kilograms > 0 && Length > 0 && Height > 0 && Count >= 0 && CruiseSpeed > 0 && FleeSpeed >= CruiseSpeed
        && FleeDistance >= 0 && Acceleration > 0 && HighestAboveGround > 0 && RespawnSeconds >= 0;
}

/// <summary>A kind of plant that grows on the seabed.</summary>
public sealed record WildPlantSpecies
{
    public required string Id { get; init; }
    public required string Name { get; init; }

    /// <summary>Tiles of open water it needs above the ground.</summary>
    public required int Height { get; init; }

    /// <summary>The most that are placed in a new world. Fewer are placed when the seabed is too small.</summary>
    public required int Count { get; init; }

    public required PlantDefinition Growth { get; init; }

    internal bool IsValid => Height > 0 && Count >= 0 && Growth.IsValid;
}

/// <summary>All fish and wild plants. The shipped ones are in wildlife.json.</summary>
public sealed record WildlifeDefinitions
{
    public required int Seed { get; init; }

    /// <summary>Columns at each side of the world that nothing lives in.</summary>
    public required int EdgeMargin { get; init; }

    /// <summary>Least distance to the player at which new fish appear, so that they never do so in view.</summary>
    public required float RespawnDistance { get; init; }

    public required IReadOnlyList<FishSpecies> Fish { get; init; }
    public required IReadOnlyList<WildPlantSpecies> Plants { get; init; }

    public static WildlifeDefinitions Load() =>
        Parse(DataFile.ReadEmbedded(typeof(WildlifeDefinitions).Assembly, "wildlife.json"));

    public static WildlifeDefinitions Parse(string json)
    {
        var definitions = DataFile.Parse<WildlifeDefinitions>(json);
        var ids = definitions.Fish.Select(fish => fish.Id).Concat(definitions.Plants.Select(plant => plant.Id));
        Require(definitions.EdgeMargin >= 0 && definitions.RespawnDistance >= 0, "A distance is negative.");
        Require(ids.Distinct().Count() == definitions.Fish.Count + definitions.Plants.Count, "A species is defined twice.");
        foreach (var fish in definitions.Fish)
        {
            Require(fish.IsValid, $"Fish '{fish.Id}' has a value out of range.");
        }

        foreach (var plant in definitions.Plants)
        {
            Require(plant.IsValid, $"Plant '{plant.Id}' has a value out of range.");
        }

        return definitions;
    }

    private static void Require(bool valid, string message)
    {
        if (!valid)
        {
            throw new InvalidDataException(message);
        }
    }
}
