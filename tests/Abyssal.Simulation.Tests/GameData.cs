using System;
using Abyssal.Simulation.World;

namespace Abyssal.Simulation.Tests;

/// <summary>Loads the data files that the game ships, so that tests also check those.</summary>
internal static class GameData
{
    public static MaterialCatalog Materials { get; } = MaterialCatalog.Load();

    public static TestMap TestMap { get; } = TestMap.Load();

    public static TileContents Tile(params (string Material, float Kilograms)[] parts)
    {
        var tile = default(TileContents);
        foreach (var (material, kilograms) in parts)
        {
            if (!tile.TryAdd(Materials[material], kilograms))
            {
                throw new InvalidOperationException("The tile has too many materials.");
            }
        }

        return tile;
    }
}
