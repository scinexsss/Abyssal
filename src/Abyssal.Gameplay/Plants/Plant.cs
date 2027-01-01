using System;

namespace Abyssal.Gameplay.Plants;

/// <summary>Plants in a pot or on the seabed. They are cut when fully grown, and then grow again.</summary>
public sealed class Plant
{
    private readonly PlantDefinition _definition;

    internal Plant(PlantDefinition definition)
    {
        _definition = definition;
        Growth = definition.StartingGrowth;
    }

    /// <summary>From 0, just cut, to 1, ready to harvest.</summary>
    public double Growth { get; private set; }

    public bool IsGrown => Growth >= 1;

    public double HarvestKilograms => _definition.HarvestKilograms;

    /// <summary>Cuts the plants and returns the organic material, or 0 when they are not grown yet.</summary>
    public double Harvest()
    {
        if (!IsGrown)
        {
            return 0;
        }

        Growth = 0;
        return HarvestKilograms;
    }

    internal void Advance(double seconds) => Growth = Math.Min(1, Growth + seconds / _definition.SecondsToGrow);
}
