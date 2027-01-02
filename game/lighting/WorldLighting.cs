using System;
using System.Linq;
using System.Numerics;
using System.Runtime.InteropServices;
using Abyssal.Gameplay.Exploration;
using Abyssal.Simulation.World;
using Abyssal.World;
using Godot;
using Vector2 = Godot.Vector2;
using Vector4 = System.Numerics.Vector4;

namespace Abyssal.Lighting;

/// <summary>
/// Lights the tiles around the camera view from the open ocean, light-giving materials and
/// <see cref="LightPoint"/>s. It hands the result to every shader that includes light.gdshaderinc, and
/// draws the haze around lamps and the darkness over what the player cannot see itself.
/// </summary>
public partial class WorldLighting : ColorRect
{
    // Tiles beyond the view whose light can still reach into it. Over this distance the light of a lamp at
    // MaterialBrightness fades to DarkBelow, so nothing appears suddenly at the edge of the screen.
    private const int Margin = 16;

    // Shared by all shaders. Declared in project.godot and explained in light.gdshaderinc.
    private static readonly StringName LightParameter = "tile_light";
    private static readonly StringName AreaParameter = "tile_light_area";
    private static readonly StringName VisibilityParameter = "tile_visibility";

    private TileWorld _world = null!;
    private BackWall _backWall = null!;
    private ExploredMap _explored = null!;
    private LightPoint[] _points = [];
    private Vector4[] _lightOf = [];

    private TileLight? _light;
    private Half[] _pixels = [];
    private ImageTexture _texture = null!;
    private float[] _visibility = [];
    private ImageTexture _visibilityTexture = null!;

    // What the current light was worked out from. Nothing is recalculated until one of these changes.
    private Rect2I _litArea;
    private long _litRevision;
    private (Transform2D Place, Vector4 Light)[] _litPoints = [];
    private Color _litLampTint;

    /// <summary>Brightness of light-giving materials, where 1 shows artwork as it was drawn.</summary>
    [Export] public float MaterialBrightness { get; set; } = 2.7f;

    /// <summary>Share of the ocean's light that comes in through a window.</summary>
    [Export] public float WindowLight { get; set; } = 0.6f;

    /// <summary>Lamp light at which the darkness begins to lift. Nothing can be seen in less.</summary>
    [Export] public float DarkBelow { get; set; } = 0.03f;

    /// <summary>Lamp light from which there is no darkness at all.</summary>
    [Export] public float ClearAbove { get; set; } = 0.12f;

    /// <summary>Share of the ocean's light in which explored places begin to stay visible without a lamp.</summary>
    [Export] public float ExploredDarkBelow { get; set; } = 0.2f;

    /// <summary>Share of the ocean's light from which explored places stay fully visible.</summary>
    [Export] public float ExploredClearAbove { get; set; } = 0.6f;

    /// <summary>Multiplies the light of light-giving materials.</summary>
    public Color LampTint { get; set; } = Colors.White;

    /// <summary>Starts lighting a world and every light point that is in the scene by now.</summary>
    public void Setup(TileWorld world, BackWall backWall, ExploredMap explored)
    {
        _world = world;
        _backWall = backWall;
        _explored = explored;
        _points = GetTree().GetNodesInGroup(LightPoint.Group).Cast<LightPoint>().ToArray();
        _litPoints = new (Transform2D, Vector4)[_points.Length];
        _lightOf = world.Materials.All
            .Select(material => material.Light is { } light
                ? ToLight(Godot.Color.FromHtml(light)) * MaterialBrightness
                : Vector4.Zero)
            .ToArray();
    }

    /// <summary>Whether the player can see a tile at all. Tiles far outside the view count as dark.</summary>
    public bool CanSee(TilePosition tile)
    {
        var place = new Vector2I(tile.X, tile.Y);
        var (x, y) = place - _litArea.Position;
        return _litArea.HasPoint(place) && _visibility[y * _litArea.Size.X + x] > 0;
    }

    public override void _Process(double delta)
    {
        var area = WorldScale.TilesInView(this, Margin);
        var pointsChanged = UpdatePoints();
        if (_light is not null && area == _litArea && _world.Revision == _litRevision && LampTint == _litLampTint
            && !pointsChanged)
        {
            return;
        }

        if (_light is null || area.Size != _litArea.Size)
        {
            Resize(area.Size);
        }

        _litArea = area;
        _litRevision = _world.Revision;
        _litLampTint = LampTint;
        Position = area.Position * WorldScale.PixelsPerTile;
        Relight(_light!, area.Position);
        RenderingServer.GlobalShaderParameterSet(AreaParameter, new Godot.Vector4(Position.X, Position.Y, Size.X, Size.Y));
    }

    /// <summary>Takes the current state of every light point. Returns whether any changed.</summary>
    private bool UpdatePoints()
    {
        var changed = false;
        for (var i = 0; i < _points.Length; i++)
        {
            var point = _points[i];
            var light = point.IsVisibleInTree() ? ToLight(point.Color) * point.Brightness : Vector4.Zero;
            var current = (point.GlobalTransform, light);
            changed |= current != _litPoints[i];
            _litPoints[i] = current;
        }

        return changed;
    }

    private void Resize(Vector2I size)
    {
        _light = new TileLight(size.X, size.Y);
        _pixels = new Half[size.X * size.Y * 4];
        _texture = ImageTexture.CreateFromImage(Image.CreateEmpty(size.X, size.Y, false, Image.Format.Rgbah));
        RenderingServer.GlobalShaderParameterSet(LightParameter, _texture);
        _visibility = new float[size.X * size.Y];
        _visibilityTexture = ImageTexture.CreateFromImage(Image.CreateEmpty(size.X, size.Y, false, Image.Format.Rf));
        RenderingServer.GlobalShaderParameterSet(VisibilityParameter, _visibilityTexture);
        Size = size * WorldScale.PixelsPerTile;
    }

    private void Relight(TileLight light, Vector2I origin)
    {
        var lampTint = ToLight(LampTint);
        for (var y = 0; y < light.Height; y++)
        {
            for (var x = 0; x < light.Width; x++)
            {
                var position = NearestInWorld(origin.X + x, origin.Y + y);
                var solid = _world.SolidAt(position);
                var own = solid is not null ? _lightOf[solid.Index - 1] * lampTint
                    : _backWall[position] is null ? Vector4.UnitW
                    : _backWall.IsWindow(position) ? Vector4.UnitW * WindowLight
                    : Vector4.Zero;
                light.Set(x, y, solid is not null, own);
            }
        }

        for (var i = 0; i < _points.Length; i++)
        {
            var (place, color) = _litPoints[i];
            var position = place.Origin / WorldScale.PixelsPerTile - origin;
            if (color == Vector4.Zero)
            {
                continue;
            }

            if (_points[i] is { BeamLength: > 0 } beam)
            {
                light.Beam(new(position.X, position.Y), place.Rotation, Mathf.DegToRad(beam.BeamWidth), beam.BeamLength, color);
            }
            else
            {
                AddPoint(light, position, color);
            }
        }

        light.Spread();
        Upload(light);
        Reveal(light, origin);
    }

    /// <summary>
    /// Works out what the player can see: what a lamp reaches, and the explored places that the ocean's
    /// light reaches. Explored caves and rooms are behind rock or walls, so they need a lamp again.
    /// </summary>
    private void Reveal(TileLight light, Vector2I origin)
    {
        var next = 0;
        for (var y = 0; y < light.Height; y++)
        {
            for (var x = 0; x < light.Width; x++)
            {
                var value = light[x, y];
                var position = NearestInWorld(origin.X + x, origin.Y + y);
                var lit = Mathf.SmoothStep(DarkBelow, ClearAbove, Math.Max(value.X, Math.Max(value.Y, value.Z)));
                var isInView = x >= Margin && x < light.Width - Margin && y >= Margin && y < light.Height - Margin;
                if (isInView && lit > 0)
                {
                    _explored.See(position, lit);
                }

                var open = Mathf.SmoothStep(ExploredDarkBelow, ExploredClearAbove, value.W);
                _visibility[next++] = Math.Max(lit, _explored[position] * open);
            }
        }

        var bytes = MemoryMarshal.AsBytes(_visibility.AsSpan());
        using var image = Image.CreateFromData(light.Width, light.Height, false, Image.Format.Rf, bytes);
        _visibilityTexture.Update(image);
    }

    /// <summary>A tile, or for one outside the world the nearest at its edge, which stands in for it.</summary>
    private TilePosition NearestInWorld(int x, int y) =>
        new(Math.Clamp(x, 0, _world.Width - 1), Math.Clamp(y, 0, _world.Height - 1));

    /// <summary>Shares a light between the four nearest tiles, so that it moves smoothly.</summary>
    private static void AddPoint(TileLight light, Vector2 position, Vector4 color)
    {
        var corner = (position - Vector2.One / 2).Floor();
        for (var i = 0; i < 4; i++)
        {
            var tile = corner + new Vector2(i % 2, i / 2);
            var distance = (tile + Vector2.One / 2).DistanceTo(position);
            light.Brighten((int)tile.X, (int)tile.Y, color * TileLight.FadeOver(distance));
        }
    }

    private void Upload(TileLight light)
    {
        var next = 0;
        for (var y = 0; y < light.Height; y++)
        {
            for (var x = 0; x < light.Width; x++)
            {
                var value = light[x, y];
                _pixels[next++] = (Half)value.X;
                _pixels[next++] = (Half)value.Y;
                _pixels[next++] = (Half)value.Z;
                _pixels[next++] = (Half)value.W;
            }
        }

        var bytes = MemoryMarshal.AsBytes(_pixels.AsSpan());
        using var image = Image.CreateFromData(light.Width, light.Height, false, Image.Format.Rgbah, bytes);
        _texture.Update(image);
    }

    private static Vector4 ToLight(Color color) => new(color.R, color.G, color.B, 0);
}
