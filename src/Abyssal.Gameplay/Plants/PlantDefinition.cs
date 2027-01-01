namespace Abyssal.Gameplay.Plants;

/// <summary>How a plant grows, and how much organic material it gives.</summary>
public sealed record PlantDefinition
{
    public required double SecondsToGrow { get; init; }
    public required double HarvestKilograms { get; init; }

    /// <summary>Growth when the game starts, from 0 to 1.</summary>
    public required double StartingGrowth { get; init; }

    internal bool IsValid => SecondsToGrow > 0 && HarvestKilograms > 0 && StartingGrowth is >= 0 and <= 1;
}
