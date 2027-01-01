using System;
using System.Collections.Generic;

namespace Abyssal.Simulation.World;

/// <summary>
/// The authoritative state of every tile, stored in chunks. It records which tiles changed so that
/// a view can redraw only those.
/// </summary>
public sealed class TileWorld
{
    /// <summary>Width and height of a chunk in tiles.</summary>
    public const int ChunkSize = Chunk.Size;

    private readonly Chunk[] _chunks;
    private readonly int _widthInChunks;
    private readonly HashSet<TilePosition> _changed = [];

    public TileWorld(int widthInChunks, int heightInChunks, MaterialCatalog materials)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(widthInChunks);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(heightInChunks);

        _widthInChunks = widthInChunks;
        _chunks = new Chunk[widthInChunks * heightInChunks];
        for (var i = 0; i < _chunks.Length; i++)
        {
            _chunks[i] = new Chunk();
        }

        Width = widthInChunks * ChunkSize;
        Height = heightInChunks * ChunkSize;
        Materials = materials;
    }

    /// <summary>Width in tiles, which is also meters.</summary>
    public int Width { get; }

    /// <summary>Height in tiles, which is also meters.</summary>
    public int Height { get; }

    public MaterialCatalog Materials { get; }

    /// <summary>Increases on every change, so that derived values know when they are out of date.</summary>
    public long Revision { get; private set; }

    public TileContents this[TilePosition position]
    {
        get => TileAt(position);
        set
        {
            TileAt(position) = value;
            _changed.Add(position);
            Revision++;
        }
    }

    /// <summary>The solid that fills a tile, or null when things can pass through it.</summary>
    public TileMaterial? SolidAt(TilePosition position) => this[position].Main(MaterialPhase.Solid, Materials);

    /// <summary>The topmost row of a column that holds a solid, or the height of the world when there is none.</summary>
    public int GroundRow(int x)
    {
        var y = 0;
        while (y < Height && SolidAt(new TilePosition(x, y)) is null)
        {
            y++;
        }

        return y;
    }

    public bool Contains(TilePosition position) =>
        (uint)position.X < (uint)Width && (uint)position.Y < (uint)Height;

    /// <summary>
    /// Moves the positions changed since the last call into <paramref name="destination"/>, each one
    /// once. There is one record of changes, so only one consumer should call this.
    /// </summary>
    public void TakeChanges(List<TilePosition> destination)
    {
        destination.AddRange(_changed);
        _changed.Clear();
    }

    private ref TileContents TileAt(TilePosition position)
    {
        if (!Contains(position))
        {
            throw new ArgumentOutOfRangeException(nameof(position), position, "The tile is outside the world.");
        }

        var chunk = (position.Y >> Chunk.SizeShift) * _widthInChunks + (position.X >> Chunk.SizeShift);
        return ref _chunks[chunk].At(position);
    }
}
