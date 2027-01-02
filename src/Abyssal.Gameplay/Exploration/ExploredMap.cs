using System;
using Abyssal.Simulation.World;

namespace Abyssal.Gameplay.Exploration;

/// <summary>
/// How well the player has seen each tile so far, from 0 for never to 1 for clearly. It never forgets.
/// Shares instead of yes and no let the edge of an explored area fade out.
/// </summary>
public sealed class ExploredMap
{
    private readonly byte[] _seen;
    private readonly int _width;

    public ExploredMap(TileWorld world)
    {
        _width = world.Width;
        _seen = new byte[world.Width * world.Height];
    }

    /// <summary>The best view of a tile so far. The tile must be in the world.</summary>
    public float this[TilePosition tile] => _seen[IndexOf(tile)] / (float)byte.MaxValue;

    /// <summary>Records a view of a tile, unless it has been seen better before.</summary>
    public void See(TilePosition tile, float clarity)
    {
        ref var seen = ref _seen[IndexOf(tile)];
        seen = Math.Max(seen, (byte)(Math.Clamp(clarity, 0, 1) * byte.MaxValue));
    }

    private int IndexOf(TilePosition tile) => tile.Y * _width + tile.X;
}
