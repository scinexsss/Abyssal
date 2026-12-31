using System.Collections.Generic;
using Abyssal.Simulation.World;

namespace Abyssal.Gameplay.Base;

/// <summary>A rectangle of tiles. X and Y are its top left tile.</summary>
public readonly record struct TileArea(int X, int Y, int Width, int Height)
{
    /// <summary>The first column to the right of the area.</summary>
    public int Right => X + Width;

    /// <summary>The first row below the area.</summary>
    public int Bottom => Y + Height;

    public bool Contains(TilePosition tile) => tile.X >= X && tile.X < Right && tile.Y >= Y && tile.Y < Bottom;

    public bool Overlaps(TileArea other) =>
        X < other.Right && other.X < Right && Y < other.Bottom && other.Y < Bottom;

    public TileArea Grow(int tiles) => new(X - tiles, Y - tiles, Width + 2 * tiles, Height + 2 * tiles);

    public TileArea Offset(TilePosition by) => this with { X = X + by.X, Y = Y + by.Y };

    /// <summary>Every tile from the top row down.</summary>
    public IEnumerable<TilePosition> Tiles()
    {
        for (var y = Y; y < Bottom; y++)
        {
            for (var x = X; x < Right; x++)
            {
                yield return new TilePosition(x, y);
            }
        }
    }
}
