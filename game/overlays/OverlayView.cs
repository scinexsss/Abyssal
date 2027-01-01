using System;
using System.Runtime.InteropServices;
using Abyssal.Simulation.World;
using Abyssal.World;
using Godot;

namespace Abyssal.Overlays;

/// <summary>
/// Colors the tiles in view by one property of the simulation. It reads the tiles into a small texture,
/// one pixel per tile, and overlay.gdshader draws them in the overlay's own colors and pattern.
/// </summary>
public partial class OverlayView : ColorRect
{
    // Stored instead of a value for tiles that have no value, such as solids.
    private const float NoValue = -1;

    private TileWorld _world = null!;
    private TilePressure _pressure = null!;
    private TileMaterial _oxygen = null!;
    private ShaderMaterial _shader = null!;
    private Overlay _current;
    private float[] _values = [];
    private ImageTexture? _texture;
    private Rect2I _shownArea;
    private long _shownRevision;

    /// <summary>Pressure, in kilopascals, at the low end of the scale.</summary>
    [Export] public float LowPressure { get; set; } = 10;

    /// <summary>Pressure, in kilopascals, at the high end. The scale between the ends is logarithmic.</summary>
    [Export] public float HighPressure { get; set; } = 10_000;

    /// <summary>Oxygen, in kilograms per cubic meter of gas, at the high end. The low end is none.</summary>
    [Export] public float HighOxygen { get; set; } = 1.2f;

    /// <summary>Raised after <see cref="Current"/> changes.</summary>
    public event Action<Overlay>? Changed;

    /// <summary>The overlay that is shown.</summary>
    public Overlay Current
    {
        get => _current;
        set
        {
            if (value == _current)
            {
                return;
            }

            _current = value;
            Visible = value != Overlay.None;
            _shownArea = default;
            _shader.SetShaderParameter("overlay", (int)value);
            _shader.SetShaderParameter("low", value == Overlay.Pressure ? LowPressure : 0);
            _shader.SetShaderParameter("high", value == Overlay.Pressure ? HighPressure : HighOxygen);
            Changed?.Invoke(value);
        }
    }

    public void Setup(TileWorld world, TilePressure pressure, TileMaterial oxygen)
    {
        _world = world;
        _pressure = pressure;
        _oxygen = oxygen;
        _shader = (ShaderMaterial)Material;
    }

    /// <summary>Shows an overlay, or hides it when it is already shown.</summary>
    public void Toggle(Overlay overlay) => Current = Current == overlay ? Overlay.None : overlay;

    /// <summary>The labels for the low and high ends of an overlay's scale.</summary>
    public (string Low, string High) ScaleOf(Overlay overlay) => overlay switch
    {
        Overlay.Pressure => ($"{LowPressure:N0} kPa", $"{HighPressure:N0} kPa"),
        Overlay.Oxygen => ("None", $"{HighOxygen:0.0} kg/m³"),
        _ => ("", ""),
    };

    public override void _UnhandledKeyInput(InputEvent @event)
    {
        if (@event.IsActionPressed("overlay_pressure"))
        {
            Toggle(Overlay.Pressure);
        }
        else if (@event.IsActionPressed("overlay_oxygen"))
        {
            Toggle(Overlay.Oxygen);
        }
    }

    public override void _Process(double delta)
    {
        if (_current == Overlay.None)
        {
            return;
        }

        var area = WorldScale.TilesInView(this, margin: 1);
        if (area == _shownArea && _world.Revision == _shownRevision)
        {
            return;
        }

        _shownArea = area;
        _shownRevision = _world.Revision;
        Position = area.Position * WorldScale.PixelsPerTile;
        Size = area.Size * WorldScale.PixelsPerTile;
        Read(area);
    }

    private void Read(Rect2I area)
    {
        if (_values.Length != area.Area)
        {
            _values = new float[area.Area];
            _texture = null;
        }

        var next = 0;
        for (var y = area.Position.Y; y < area.End.Y; y++)
        {
            for (var x = area.Position.X; x < area.End.X; x++)
            {
                var position = new TilePosition(x, y);
                _values[next++] = _world.Contains(position) ? ValueAt(position) ?? NoValue : NoValue;
            }
        }

        var bytes = MemoryMarshal.AsBytes(_values.AsSpan());
        using var image = Image.CreateFromData(area.Size.X, area.Size.Y, false, Image.Format.Rf, bytes);
        if (_texture is null || _texture.GetWidth() != area.Size.X)
        {
            _texture = ImageTexture.CreateFromImage(image);
            _shader.SetShaderParameter("values", _texture);
        }
        else
        {
            _texture.Update(image);
        }

        _shader.SetShaderParameter("tiles", (Vector2)area.Size);
    }

    /// <summary>A tile's value in the unit of the current overlay's scale, or null when it has none.</summary>
    private float? ValueAt(TilePosition position)
    {
        var tile = _world[position];
        if (_world.SolidAt(position) is not null)
        {
            return null;
        }

        if (_current == Overlay.Pressure)
        {
            return _pressure.At(position);
        }

        var open = tile.OpenFraction(_world.Materials);
        return tile.IsDry(_world.Materials) ? tile.MassOf(_oxygen) / open : null;
    }
}
