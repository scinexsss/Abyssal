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
/// draws the haze around lamps itself.
/// </summary>
public partial class WorldLighting : ColorRect
{
    // Tiles beyond the view whose light can still reach into it.
    private const int Margin = 16;

    // Shared by all shaders. Declared in project.godot and explained in light.gdshaderinc.
    private static readonly StringName LightParameter = "tile_light";
    private static readonly StringName AreaParameter = "tile_light_area";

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
    private (Vector2 Position, Vector4 Light)[] _litPoints = [];

    /// <summary>Brightness of light-giving materials, where 1 shows artwork as it was drawn.</summary>
    [Export] public float MaterialBrightness { get; set; } = 1.9f;

    /// <summary>Starts lighting a world and every light point that is in the scene by now.</summary>
    public void Setup(TileWorld world, BackWall backWall)
    {
        _world = world;
        _backWall = backWall;
        _points = GetTree().GetNodesInGroup(LightPoint.Group).Cast<LightPoint>().ToArray();
        _litPoints = new (Vector2, Vector4)[_points.Length];
        _lightOf = world.Materials.All
            .Select(material => material.Light is { } light
                ? ToLight(Godot.Color.FromHtml(light)) * MaterialBrightness
                : Vector4.Zero)
            .ToArray();
    }

    public override void _Process(double delta)
    {
        var area = FindArea();
        var pointsChanged = UpdatePoints();
        if (_light is not null && area == _litArea && _world.Revision == _litRevision && !pointsChanged)
        {
            return;
        }

        if (_light is null || area.Size != _litArea.Size)
        {
            Resize(area.Size);
        }

        _litArea = area;
        _litRevision = _world.Revision;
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
            var current = (point.GlobalPosition, light);
            changed |= current != _litPoints[i];
            _litPoints[i] = current;
        }

        return changed;
    }

    /// <summary>The tiles in view and a margin around them.</summary>
    private Rect2I FindArea()
    {
        var view = GetViewport().GetCanvasTransform().AffineInverse() * GetViewportRect();
        var first = WorldScale.TileAt(view.Position);

        // The size depends only on the zoom, so that moving does not allocate a new texture.
        var size = (Vector2I)(view.Size / WorldScale.PixelsPerTile).Ceil() + Vector2I.One * (2 * Margin + 1);
        return new Rect2I(first.X - Margin, first.Y - Margin, size);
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
        for (var y = 0; y < light.Height; y++)
        {
            for (var x = 0; x < light.Width; x++)
            {
                // Outside the world counts as whatever is at its nearest edge.
                var position = new TilePosition(
                    Math.Clamp(origin.X + x, 0, _world.Width - 1),
                    Math.Clamp(origin.Y + y, 0, _world.Height - 1));
                var solid = _world.SolidAt(position);
                var own = solid is not null ? _lightOf[solid.Index - 1]
                    : _backWall[position] is null ? Vector4.UnitW
                    : Vector4.Zero;
                light.Set(x, y, solid is not null, own);
            }
        }

        foreach (var (position, color) in _litPoints)
        {
            AddPoint(light, position / WorldScale.PixelsPerTile - origin, color);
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
