using Abyssal.Gameplay.Player;
using Abyssal.Simulation.World;

namespace Abyssal.Gameplay.Base;

/// <summary>Where people get their oxygen: the base's rooms, an air pocket, or the tank of a worn suit.</summary>
public sealed class Breathing(PlayerSettings settings, TileWorld world, TileMaterial oxygen, ResearchBase researchBase)
{
    /// <summary>Whether the base's rooms have enough oxygen to breathe.</summary>
    public bool IsBaseBreathable => researchBase.Air.OxygenPerTile >= settings.LeastBreathableKilogramsPerTile;

    /// <summary>Removes the oxygen for a breath and returns how much there was, which is 0 when they cannot breathe.</summary>
    public double Take(TilePosition position, DivingSuit suit, double kilograms)
    {
        var tile = world[position];
        if (tile.IsDry(world.Materials))
        {
            if (researchBase.IsInside(position))
            {
                if (IsBaseBreathable)
                {
                    return researchBase.Air.TakeOxygen(kilograms);
                }
            }
            else if (tile.MassOf(oxygen) is var available && available >= settings.LeastBreathableKilogramsPerTile)
            {
                world[position] = tile.With(oxygen, (float)(available - kilograms));
                return kilograms;
            }
        }

        return suit.IsWorn ? suit.TakeOxygen(kilograms) : 0;
    }
}
