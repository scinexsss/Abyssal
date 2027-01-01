using Abyssal.Gameplay.Plants;
using Abyssal.Simulation.World;

namespace Abyssal.Gameplay.Wildlife;

/// <summary>A plant on the seabed. Its tile is the open one above the ground it grows from.</summary>
public sealed class WildPlant
{
    internal WildPlant(WildPlantSpecies species, TilePosition tile)
    {
        Species = species;
        Tile = tile;
        Plant = new Plant(species.Growth);
    }

    public WildPlantSpecies Species { get; }

    public TilePosition Tile { get; }

    public Plant Plant { get; }
}
