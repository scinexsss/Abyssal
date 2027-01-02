using System;
using System.Runtime.InteropServices;
using Abyssal.Gameplay.Base;
using Abyssal.Gameplay.Exploration;
using Abyssal.Player;
using Abyssal.Simulation.World;
using Abyssal.World;
using Godot;

namespace Abyssal.Sight;

/// <summary>
/// Decides what the player can see, and covers the rest of the world in darkness. Visible is everything
/// on the camera with a clear line to the character, lit or not, and open sea that was seen before.
/// Shaders that draw in front of the darkness get the result through sight.gdshaderinc.
/// </summary>
public partial class PlayerSight : ColorRect
{
    // Tiles beyond the view, so that its edge blends into tiles that are worked out as well.
    private const int Margin = 2;

    // Less than this is too dark to tell what a tile is. The shaders show nothing of a half or less.
    private const float Recognizable = 0.6f;

    // Shared by all shaders. Declared in project.godot and explained in sight.gdshaderinc.
    private static readonly StringName VisibilityParameter = "tile_visibility";
    private static readonly StringName AreaParameter = "tile_visibility_area";

    private TileWorld _world = null!;
    private BackWall _backWall = null!;
    private WaterLock _waterLock = null!;
    private PlayerCharacter _player = null!;
    private ExploredMap _explored = null!;

    private SightField? _sight;
    private float[] _pixels = [];
    private ImageTexture _texture = null!;

    // What the current sight was worked out from. Nothing is recalculated until one of these changes.
    private (Rect2I Area, long Revision, Vector2 Eyes, WaterLockState Lock) _shown;

    public void Setup(TileWorld world, BackWall backWall, WaterLock waterLock, PlayerCharacter player)
    {
        _world = world;
        _backWall = backWall;
        _waterLock = waterLock;
        _player = player;
        _explored = new ExploredMap(world);
    }

    /// <summary>Whether the player can see what is in a tile. Tiles outside the view do not count.</summary>
    public bool CanSee(TilePosition tile)
    {
        var (x, y) = new Vector2I(tile.X, tile.Y) - _shown.Area.Position;
        return _sight is not null && x >= 0 && x < _sight.Width && y >= 0 && y < _sight.Height
            && _sight[x, y] >= Recognizable;
    }

    public override void _Process(double delta)
    {
        var area = WorldScale.TilesInView(this, Margin);
        var current = (area, _world.Revision, _player.Eyes, _waterLock.State);
        if (_sight is not null && current == _shown)
        {
            return;
        }

        if (_sight is null || area.Size != _shown.Area.Size)
        {
            Resize(area.Size);
        }

        _shown = current;
        Position = area.Position * WorldScale.PixelsPerTile;
        Look(_sight!, area.Position);
        RenderingServer.GlobalShaderParameterSet(AreaParameter, new Vector4(Position.X, Position.Y, Size.X, Size.Y));
    }

    private void Resize(Vector2I size)
    {
        _sight = new SightField(size.X, size.Y);
        _pixels = new float[size.X * size.Y];
        _texture = ImageTexture.CreateFromImage(Image.CreateEmpty(size.X, size.Y, false, Image.Format.Rf));
        RenderingServer.GlobalShaderParameterSet(VisibilityParameter, _texture);
        Size = size * WorldScale.PixelsPerTile;
    }

    private void Look(SightField sight, Vector2I origin)
    {
        for (var y = 0; y < sight.Height; y++)
        {
            for (var x = 0; x < sight.Width; x++)
            {
                sight.SetBlocked(x, y, IsBlocked(NearestInWorld(origin.X + x, origin.Y + y)));
            }
        }

        var eyes = _player.Eyes / WorldScale.PixelsPerTile - origin;
        sight.LookFrom(new(eyes.X, eyes.Y));
        RememberOpenSea(sight, origin);
        sight.ShowSurfaces();
        Upload(sight);
    }

    /// <summary>Keeps explored sea visible. Caves and rooms have a back wall, and must be in sight.</summary>
    private void RememberOpenSea(SightField sight, Vector2I origin)
    {
        for (var y = 0; y < sight.Height; y++)
        {
            for (var x = 0; x < sight.Width; x++)
            {
                var position = NearestInWorld(origin.X + x, origin.Y + y);
                if (_backWall[position] is null && !IsBlocked(position))
                {
                    _explored.See(position, sight[x, y]);
                    sight.Raise(x, y, _explored[position]);
                }
            }
        }
    }

    private void Upload(SightField sight)
    {
        var next = 0;
        for (var y = 0; y < sight.Height; y++)
        {
            for (var x = 0; x < sight.Width; x++)
            {
                _pixels[next++] = sight[x, y];
            }
        }

        var bytes = MemoryMarshal.AsBytes(_pixels.AsSpan());
        using var image = Image.CreateFromData(sight.Width, sight.Height, false, Image.Format.Rf, bytes);
        _texture.Update(image);
    }

    // A closed hatch is not a solid tile, so the lock must be asked.
    private bool IsBlocked(TilePosition position) =>
        _world.SolidAt(position) is not null
        || (!_waterLock.IsInnerHatchOpen && _waterLock.InnerHatch.Contains(position))
        || (!_waterLock.IsOuterHatchOpen && _waterLock.OuterHatch.Contains(position));

    /// <summary>A tile, or for one outside the world the nearest at its edge, which stands in for it.</summary>
    private TilePosition NearestInWorld(int x, int y) =>
        new(Math.Clamp(x, 0, _world.Width - 1), Math.Clamp(y, 0, _world.Height - 1));
}
