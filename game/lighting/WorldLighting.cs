using System;
using System.Linq;
using System.Numerics;
using System.Runtime.InteropServices;
using Abyssal.Simulation.World;
using Abyssal.World;
using Godot;
using Vector2 = Godot.Vector2;
using Vector4 = System.Numerics.Vector4;

namespace Abyssal.Lighting;

/// <summary>
/// Lights the tiles around the camera view from the open ocean, light-giving materials and
/// <see cref="LightPoint"/>s. It hands the result to every shader that includes light.gdshaderinc, and
/// draws the haze around lamps and the darkness away from them itself.
/// </summary>
public partial class WorldLighting : ColorRect
{
    // Tiles beyond the view whose light can still reach into it. Over this distance the light of a lamp at
    // MaterialBrightness fades to DarkBelow, so nothing appears suddenly at the edge of the screen.
    private const int Margin = 16;

    // Shared by all shaders. Declared in project.godot and explained in light.gdshaderinc.
    private static readonly StringName LightParameter = "tile_light";
    private static readonly StringName AreaParameter = "tile_light_area";
    private static readonly StringName SightParameter = "sight_range";

    private TileWorld _world = null!;
    private BackWall _backWall = null!;
    private LightPoint[] _points = [];
    private Vector4[] _lightOf = [];

    private TileLight? _light;
    private Half[] _pixels = [];
    private ImageTexture _texture = null!;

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

    /// <summary>Multiplies the light of light-giving materials.</summary>
    public Color LampTint { get; set; } = Colors.White;

    /// <summary>Starts lighting a world and every light point that is in the scene by now.</summary>
    public void Setup(TileWorld world, BackWall backWall)
    {
        _world = world;
        _backWall = backWall;
        _points = GetTree().GetNodesInGroup(LightPoint.Group).Cast<LightPoint>().ToArray();
        _litPoints = new (Transform2D, Vector4)[_points.Length];
        _lightOf = world.Materials.All
            .Select(material => material.Light is { } light
                ? ToLight(Godot.Color.FromHtml(light)) * MaterialBrightness
                : Vector4.Zero)
            .ToArray();
        RenderingServer.GlobalShaderParameterSet(SightParameter, new Vector2(DarkBelow, ClearAbove));
    }

    /// <summary>Whether enough lamp light reaches a tile to see it. Tiles far outside the view count as dark.</summary>
    public bool CanSee(TilePosition tile)
    {
        var place = new Vector2I(tile.X, tile.Y);
        if (_light is null || !_litArea.HasPoint(place))
        {
            return false;
        }

        var light = _light[place.X - _litArea.Position.X, place.Y - _litArea.Position.Y];
        return Math.Max(light.X, Math.Max(light.Y, light.Z)) > DarkBelow;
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
        Size = size * WorldScale.PixelsPerTile;
    }

    private void Relight(TileLight light, Vector2I origin)
    {
        var lampTint = ToLight(LampTint);
        for (var y = 0; y < light.Height; y++)
        {
            for (var x = 0; x < light.Width; x++)
            {
                // Outside the world counts as whatever is at its nearest edge.
                var position = new TilePosition(
                    Math.Clamp(origin.X + x, 0, _world.Width - 1),
                    Math.Clamp(origin.Y + y, 0, _world.Height - 1));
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
    }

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
