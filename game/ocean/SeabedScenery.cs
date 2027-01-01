using System;
using System.Collections.Generic;
using Abyssal.Lighting;
using Abyssal.Simulation.World;
using Abyssal.World;
using Godot;

namespace Abyssal.Ocean;

/// <summary>
/// Scatters plants and loose rocks over the open seabed. They are pictures only: nothing can touch or
/// harvest them, and one disappears when its ground is dug away or its space is built on. The same
/// world always gets the same scenery.
/// </summary>
public partial class SeabedScenery : Node2D
{
    private const float PixelsPerTile = 128;

    private static readonly Prop[] Props =
    [
        new("kelp_tall", Width: 1, Height: 3, Weight: 5, IsPlant: true),
        new("kelp_short", Width: 1, Height: 2, Weight: 6, IsPlant: true),
        new("coral", Width: 1, Height: 1, Weight: 2, IsPlant: false),
        new("rocks_small", Width: 1, Height: 1, Weight: 5, IsPlant: false),
        new("rocks_large", Width: 2, Height: 1, Weight: 3, IsPlant: false),
    ];

    private readonly Dictionary<TilePosition, Sprite2D> _sprites = [];
    private readonly CanvasTexture[] _textures = new CanvasTexture[Props.Length];
    private TileWorld _world = null!;
    private BackWall _backWall = null!;
    private Material _still = null!;
    private Material _swaying = null!;

    /// <summary>Share of the open seabed that has something on it.</summary>
    [Export] public float Density { get; set; } = 0.5f;

    /// <summary>Covers a new world's seabed and follows the changes to it.</summary>
    public void Setup(TileWorld world, BackWall backWall, TileWorldView view)
    {
        _world = world;
        _backWall = backWall;
        _still = GD.Load<Material>("res://lighting/lit.tres");
        _swaying = GD.Load<Material>("res://lighting/swaying.tres");
        for (var i = 0; i < Props.Length; i++)
        {
            _textures[i] = LitTexture.Load($"res://ocean/scenery/{Props[i].Name}");
        }

        for (var x = 0; x < world.Width; x++)
        {
            if (FindSeabed(x) is { } position)
            {
                Place(position);
            }
        }

        view.TilesChanged += RemoveFrom;
    }

    /// <summary>The open tile above the topmost ground in a column, unless the base is in the way.</summary>
    private TilePosition? FindSeabed(int x)
    {
        for (var y = 1; y < _world.Height; y++)
        {
            if (_world.SolidAt(new(x, y)) is { } ground)
            {
                return ground.IsStructural ? null : new TilePosition(x, y - 1);
            }
        }

        return null;
    }

    private void Place(TilePosition position)
    {
        var random = new Random(HashCodeOf(position));
        if (random.NextSingle() >= Density)
        {
            return;
        }

        var index = PickProp(random);
        var prop = Props[index];
        for (var i = 0; i < prop.Width; i++)
        {
            if (!HasRoom(new(position.X + i, position.Y), prop.Height))
            {
                return;
            }
        }

        var texture = _textures[index];
        var isMirrored = random.Next(2) == 0;
        var size = random.NextSingle() * 0.35f + 0.75f;
        var sprite = new Sprite2D
        {
            Texture = texture,
            Material = prop.IsPlant ? _swaying : _still,
            Offset = new Vector2(0, -texture.GetHeight() / 2f),
            Scale = new Vector2(isMirrored ? -size : size, size) * WorldScale.PixelsPerTile / PixelsPerTile,

            // Sunk a little, because the ground's outline is uneven.
            Position = new Vector2(position.X + prop.Width / 2f, position.Y + 1.08f) * WorldScale.PixelsPerTile,
        };
        AddChild(sprite);
        for (var x = 0; x < prop.Width; x++)
        {
            for (var y = 0; y <= prop.Height; y++)
            {
                // Listed under its ground and every tile it fills, so that a change to any of them finds it.
                _sprites[new(position.X + x, position.Y + 1 - y)] = sprite;
            }
        }
    }

    private bool HasRoom(TilePosition foot, int height)
    {
        var ground = new TilePosition(foot.X, foot.Y + 1);
        if (!_world.Contains(ground) || _world.SolidAt(ground) is not { IsStructural: false })
        {
            return false;
        }

        for (var y = 0; y < height; y++)
        {
            var tile = new TilePosition(foot.X, foot.Y - y);
            if (!_world.Contains(tile)
                || _world.SolidAt(tile) is not null
                || _backWall[tile] is not null
                || _sprites.ContainsKey(tile))
            {
                return false;
            }
        }

        return true;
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

    // HashCode.Combine differs between runs, and this must not.
    private static int HashCodeOf(TilePosition position) => position.X * 73856093 ^ position.Y * 19349663;

    /// <param name="Name">Name of its picture in ocean/scenery.</param>
    /// <param name="Width">Tiles of level ground it needs.</param>
    /// <param name="Height">Open tiles it needs above the ground.</param>
    /// <param name="Weight">How often it is picked compared to the others.</param>
    /// <param name="IsPlant">Whether it sways in the current.</param>
    private sealed record Prop(string Name, int Width, int Height, int Weight, bool IsPlant);
}
