using System.IO;
using System.Linq;

namespace Abyssal.Gameplay.Base;

/// <summary>How fast a machine wears out in use, and how fast maintenance restores it.</summary>
public sealed record UpkeepDefinition
{
    public required double SecondsToWearOut { get; init; }
    public required double SecondsToRestore { get; init; }

    internal void Validate(string id) => Definition.Require(SecondsToWearOut > 0 && SecondsToRestore > 0, id, "upkeep");
}

public sealed record ReactorDefinition
{
    public required double FuelCapacityKilograms { get; init; }
    public required double StartingFuelKilograms { get; init; }

    /// <summary>Energy from burning one kilogram of organic material.</summary>
    public required double KilojoulesPerKilogram { get; init; }

    public required double Kilowatts { get; init; }

    internal void Validate(string id) => Definition.Require(
        KilojoulesPerKilogram > 0 && Kilowatts > 0
            && StartingFuelKilograms >= 0 && StartingFuelKilograms <= FuelCapacityKilograms,
        id,
        "reactor");
}

public sealed record BatteryDefinition
{
    public required double CapacityKilojoules { get; init; }
    public required double StartingKilojoules { get; init; }

    internal void Validate(string id) => Definition.Require(
        CapacityKilojoules > 0 && StartingKilojoules >= 0 && StartingKilojoules <= CapacityKilojoules, id, "battery");
}

public sealed record OxygenSynthesizerDefinition
{
    public required double KilogramsPerSecond { get; init; }
    public required double Kilowatts { get; init; }

    internal void Validate(string id) =>
        Definition.Require(KilogramsPerSecond > 0 && Kilowatts > 0, id, "oxygenSynthesizer");
}

public sealed record PlantPotDefinition
{
    public required double SecondsToGrow { get; init; }
    public required double HarvestKilograms { get; init; }

    /// <summary>Growth when the game starts, from 0 to 1.</summary>
    public required double StartingGrowth { get; init; }

    internal void Validate(string id) => Definition.Require(
        SecondsToGrow > 0 && HarvestKilograms > 0 && StartingGrowth is >= 0 and <= 1, id, "plantPot");
}

public sealed record SuitRefillDefinition
{
    public required double KilogramsPerSecond { get; init; }

    /// <summary>Energy used to take one kilogram of oxygen out of the seawater.</summary>
    public required double KilojoulesPerKilogram { get; init; }

    internal void Validate(string id) =>
        Definition.Require(KilogramsPerSecond > 0 && KilojoulesPerKilogram > 0, id, "suitRefill");
}

/// <summary>
/// Needs that crew can refill at a piece of furniture. It never runs out, because the game has no stores
/// of food or drink yet.
/// </summary>
public sealed record CrewSupplyDefinition
{
    /// <summary>Ids of needs in crew.json.</summary>
    public required string[] Needs { get; init; }

    /// <summary>Columns of the furniture where one person each fits, counted from its left.</summary>
    public required int[] Places { get; init; }

    /// <summary>Whether each crew member has a place of their own, such as a bed.</summary>
    public bool IsPersonal { get; init; }

    internal void Validate(string id, int width) => Definition.Require(
        Needs.Length > 0 && Places.Length > 0 && Places.All(place => place >= 0 && place < width), id, "crewSupply");
}

internal static class Definition
{
    public static void Require(bool valid, string id, string part)
    {
        if (!valid)
        {
            throw new InvalidDataException($"Fixture '{id}' has a value out of range in its {part}.");
        }
    }
}
