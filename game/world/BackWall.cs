using System.Collections.Generic;
using Abyssal.Simulation.World;

namespace Abyssal.World;

/// <summary>
/// The rock seen behind caves and dug tunnels, and the wall behind rooms. It is scenery: it is set up
/// once from the world's starting state, and the simulation does not know about it.
/// </summary>
public sealed class BackWall
{
    private readonly TileMaterial?[] _materials;
    private readonly HashSet<TilePosition> _windows = [];
    private readonly int _width;

    /// <summary>Covers each column from its first solid tile down, continuing the last solid behind gaps.</summary>
    public BackWall(TileWorld world)
    {
        _width = world.Width;
        var height = world.Height;
        _materials = new TileMaterial?[_width * height];
        for (var x = 0; x < _width; x++)
        {
            TileMaterial? material = null;
            for (var y = 0; y < height; y++)
            {
                material = world.SolidAt(new(x, y)) ?? material;
                _materials[y * _width + x] = material;
            }
        }
    }

    /// <summary>Puts a wall behind some tiles. Do this before the wall is drawn.</summary>
    public void Cover(IEnumerable<TilePosition> tiles, TileMaterial material)
    {
        foreach (var tile in tiles)
        {
            _materials[tile.Y * _width + tile.X] = material;
        }
    }

    /// <summary>Sets glass into the wall behind some tiles. Do this before the wall is drawn.</summary>
    public void Glaze(IEnumerable<TilePosition> tiles) => _windows.UnionWith(tiles);

    /// <summary>Whether the ocean shows through glass in the wall.</summary>
    public bool IsWindow(TilePosition position) => _windows.Contains(position);

    /// <summary>The wall's material, or null where the open ocean shows. The tile must be in the world.</summary>
    public TileMaterial? this[TilePosition position] => _materials[position.Y * _width + position.X];
}
