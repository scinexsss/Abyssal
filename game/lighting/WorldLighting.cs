using System;
using System.Linq;
using System.Numerics;
using System.Runtime.InteropServices;
using Abyssal.Player;
using Abyssal.Simulation.World;
using Abyssal.World;
using Godot;
using Vector2 = Godot.Vector2;
using Vector4 = System.Numerics.Vector4;

namespace Abyssal.Lighting;

/// <summary>
/// Lights the tiles around the camera view from the open ocean, light-giving materials and the
/// player's helmet. It covers the world with one rectangle, so lights need no nodes of their own.
/// </summary>
public partial class WorldLighting : ColorRect
{
    // Tiles beyond the view whose light can still reach into it.
    private const int Margin = 16;

    private TileWorld _world = null!;
    private BackWall _backWall = null!;
    private PlayerCharacter _player = null!;
    private ShaderMaterial _shader = null!;
    private Vector4[] _lightOf = [];

    private TileLight? _light;
    private Half[] _pixels = [];
    private ImageTexture _texture = null!;

    // What the current light was worked out from. Nothing is recalculated until one of these changes.
    private Rect2I _litArea;
    private long _litRevision;
    private Vector2 _litLamp;

    /// <summary>Brightness of light-giving materials, where 1 shows artwork as it was drawn.</summary>
    [Export] public float MaterialBrightness { get; set; } = 1.7f;

    /// <summary>Brightness of the lamp on the player's helmet.</summary>
    [Export] public float HelmetBrightness { get; set; } = 0.6f;

    public void Setup(TileWorld world, BackWall backWall, PlayerCharacter player)
    {
        _world = world;
        _backWall = backWall;
        _player = player;
        _lightOf = world.Materials.All
            .Select(material => material.Light is { } light
                ? ToLight(Godot.Color.FromHtml(light)) * MaterialBrightness
                : Vector4.Zero)
            .ToArray();
        _shader = (ShaderMaterial)Material;
    }

    public override void _Process(double delta)
    {
        var area = FindArea();
        var lamp = _player.LampPosition;
        if (_light is not null && area == _litArea && _world.Revision == _litRevision && lamp == _litLamp)
        {
            return;
        }

        if (_light is null || area.Size != _litArea.Size)
        {
            Resize(area.Size);
        }

        _litArea = area;
        _litRevision = _world.Revision;
        _litLamp = lamp;
        Position = area.Position * WorldScale.PixelsPerTile;
        Relight(_light!, area.Position, lamp);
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
        _shader.SetShaderParameter("light_map", _texture);
        Size = size * WorldScale.PixelsPerTile;
    }

    private void Relight(TileLight light, Vector2I origin, Vector2 lamp)
    {
        for (var y = 0; y < light.Height; y++)
        {
            for (var x = 0; x < light.Width; x++)
            {
                // Outside the world counts as whatever is at its nearest edge.
                var position = new TilePosition(
                    Math.Clamp(origin.X + x, 0, _world.Width - 1),
                    Math.Clamp(origin.Y + y, 0, _world.Height - 1));
                var solid = _world[position].Main(MaterialPhase.Solid, _world.Materials);
                var own = solid is not null ? _lightOf[solid.Index - 1]
                    : _backWall[position] is null ? Vector4.UnitW
                    : Vector4.Zero;
                light.Set(x, y, solid is not null, own);
            }
        }

        AddLamp(light, lamp / WorldScale.PixelsPerTile - origin);
        light.Spread();
        Upload(light);
    }

    /// <summary>Shares the helmet's light between the four nearest tiles, so that it moves smoothly.</summary>
    private void AddLamp(TileLight light, Vector2 position)
    {
        var color = ToLight(_player.LampColor) * HelmetBrightness;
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
