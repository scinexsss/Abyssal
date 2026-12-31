namespace Abyssal.Simulation.World;

/// <summary>A square block of tiles, and the unit in which the world is stored.</summary>
internal sealed class Chunk
{
    // A power of two, so that finding a tile's chunk is a shift and a mask.
    public const int SizeShift = 5;
    public const int Size = 1 << SizeShift;
    private const int Mask = Size - 1;

    private readonly TileContents[] _tiles = new TileContents[Size * Size];

    /// <summary>Finds a tile by its world position, using only the part that falls inside a chunk.</summary>
    public ref TileContents At(TilePosition position) =>
        ref _tiles[((position.Y & Mask) << SizeShift) | (position.X & Mask)];
}
