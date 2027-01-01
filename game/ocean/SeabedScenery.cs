using System;
using System.Collections.Generic;
using System.Linq;
using Abyssal.Gameplay.Wildlife;
using Abyssal.Lighting;
using Abyssal.Simulation.World;
using Abyssal.World;
using Godot;

namespace Abyssal.Ocean;

/// <summary>
/// Scatters coral and loose rocks over the open seabed, between the wild plants. They are pictures only:
/// nothing can touch them, and one disappears when its ground is dug away or its space is built on. The same
/// world always gets the same scenery.
/// </summary>
public partial class SeabedScenery : Node2D
{
    private const float PixelsPerTile = 128;

    // Rows that the ground may drop under one prop. The sediment around it hides that much.
    private const int MaxDrop = 1;

    private static readonly Prop[] Props =
    [
        new("coral", Width: 1, Height: 1, Weight: 2),
        new("rocks_small", Width: 1, Height: 1, Weight: 5),
        new("rocks_large", Width: 2, Height: 1, Weight: 4),
        new("rocks_wide", Width: 3, Height: 1, Weight: 2),
    ];

    private readonly Dictionary<TilePosition, Sprite2D> _sprites = [];
    private readonly HashSet<TilePosition> _wildPlants = [];
    private readonly CanvasTexture[] _textures = new CanvasTexture[Props.Length];
    private TileWorld _world = null!;
    private BackWall _backWall = null!;
    private Material _material = null!;
    private SedimentView _sediment = null!;

    /// <summary>Share of the open seabed that has something on it.</summary>
    [Export] public float Density { get; set; } = 0.3f;

    /// <summary>Covers a new world's seabed and follows the changes to it.</summary>
    public void Setup(
        TileWorld world, BackWall backWall, TileWorldView view, SedimentView sediment, IReadOnlyList<WildPlant> wildPlants)
    {
        _sediment = sediment;
        _world = world;
        _backWall = backWall;
        _material = GD.Load<Material>("res://lighting/lit.tres");
        _wildPlants.UnionWith(wildPlants.Select(plant => plant.Tile));
        for (var i = 0; i < Props.Length; i++)
        {
            _textures[i] = LitTexture.Load($"res://ocean/scenery/{Props[i].Name}");
        }

        for (var x = 0; x < world.Width; x++)
        {
            Place(x);
        }

        view.TilesChanged += RemoveFrom;
    }

    private void Place(int x)
    {
        // Spread out, because neighboring seeds give similar first numbers.
        var random = new Random(x * 73856093);
        if (random.NextSingle() >= Density)
        {
            return;
        }

        var index = PickProp(random);
        var prop = Props[index];
        if (!HasRoom(x, prop))
        {
            return;
        }

        // The ground drops away under some of them, so they stand as deep as their lowest side needs.
        var middle = x + prop.Width / 2f;
        var foot = Mathf.Max(
            _sediment.SurfaceAt(middle - prop.Width * 0.35f), _sediment.SurfaceAt(middle + prop.Width * 0.35f));
        var texture = _textures[index];
        var isMirrored = random.Next(2) == 0;
        var size = random.NextSingle() * 0.35f + 0.75f;
        var sprite = new Sprite2D
        {
            Texture = texture,
            Material = _material,
            Offset = new Vector2(0, -texture.GetHeight() / 2f),
            Scale = new Vector2(isMirrored ? -size : size, size) * WorldScale.PixelsPerTile / PixelsPerTile,

            // Sunk a little. The sediment is drawn in front, and covers the foot.
            Position = new Vector2(middle, foot + 0.1f) * WorldScale.PixelsPerTile,
        };
        AddChild(sprite);
        for (var column = x; column < x + prop.Width; column++)
        {
            for (var y = 0; y <= prop.Height; y++)
            {
                // Listed under its ground and every tile it fills, so that a change to any of them finds it.
                _sprites[new(column, _sediment.GroundRow(column) - y)] = sprite;
            }
        }
    }

    /// <summary>Whether the ground is even enough for a prop, and free of everything else. It may lie under the base.</summary>
    private bool HasRoom(int x, Prop prop)
    {
        if (x + prop.Width > _world.Width)
        {
            return false;
        }

        int highest = int.MaxValue, lowest = 0;
        for (var column = x; column < x + prop.Width; column++)
        {
            var ground = _sediment.GroundRow(column);
            highest = Math.Min(highest, ground);
            lowest = Math.Max(lowest, ground);
            for (var y = 1; y <= prop.Height; y++)
            {
                var tile = new TilePosition(column, ground - y);
                if (!_world.Contains(tile)
                    || _world.SolidAt(tile) is not null
                    || _backWall[tile] is not null
                    || _wildPlants.Contains(tile)
                    || _sprites.ContainsKey(tile))
                {
                    return false;
                }
            }
        }

        return lowest - highest <= MaxDrop;
    }

    private void RemoveFrom(IReadOnlyList<TilePosition> tiles)
    {
        foreach (var tile in tiles)
        {
            // Another tile of the same sprite may have removed it already.
            if (_sprites.Remove(tile, out var sprite) && IsInstanceValid(sprite))
            {
                sprite.QueueFree();
            }
        }
    }

    private static int PickProp(Random random)
    {
        var total = 0;
        foreach (var prop in Props)
        {
            total += prop.Weight;
        }

        var left = random.Next(total);
        var index = 0;
        while (left >= Props[index].Weight)
        {
            left -= Props[index++].Weight;
        }

        return index;
    }

    /// <param name="Name">Name of its picture in ocean/scenery.</param>
    /// <param name="Width">Tiles of fairly level ground it needs.</param>
    /// <param name="Height">Open tiles it needs above the ground.</param>
    /// <param name="Weight">How often it is picked compared to the others.</param>
    private sealed record Prop(string Name, int Width, int Height, int Weight);
}
