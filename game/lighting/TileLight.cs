using System;
using System.Numerics;

namespace Abyssal.Lighting;

/// <summary>
/// Spreads light over a rectangle of tiles. Light fades a little with each open tile and a lot with
/// each solid one, so it fills rooms, passes through openings and soaks into the surface of walls.
/// X, Y and Z are the red, green and blue of lamps. W is the share of the ocean's light, kept apart
/// because the brighter of a warm and a cold light, taken per color, would be a third color.
/// </summary>
public sealed class TileLight
{
    private const float OpenStep = 0.885f;
    private const float SolidStep = 0.66f;

    // Each round carries light around one more kind of bend. Two are enough for caves and rooms.
    private const int Rounds = 2;

    // A diagonal step is longer than a straight one, so it loses more light.
    private static readonly float OpenDiagonal = MathF.Pow(OpenStep, MathF.Sqrt(2));
    private static readonly float SolidDiagonal = MathF.Pow(SolidStep, MathF.Sqrt(2));

    // A border of unlit tiles around the rectangle saves checking for its edges.
    private readonly Vector4[] _light;
    private readonly bool[] _solid;
    private readonly int _stride;

    public TileLight(int width, int height)
    {
        Width = width;
        Height = height;
        _stride = width + 2;
        _light = new Vector4[_stride * (height + 2)];
        _solid = new bool[_light.Length];
    }

    public int Width { get; }

    public int Height { get; }

    public Vector4 this[int x, int y] => _light[IndexOf(x, y)];

    /// <summary>The share of light left after a distance, in tiles, through open space.</summary>
    public static float FadeOver(float distance) => MathF.Pow(OpenStep, distance);

    /// <summary>Resets a tile to the light it gives off itself.</summary>
    public void Set(int x, int y, bool isSolid, Vector4 light)
    {
        var index = IndexOf(x, y);
        _solid[index] = isSolid;
        _light[index] = light;
    }

    /// <summary>Raises a tile's light to at least this much. Tiles outside the rectangle are ignored.</summary>
    public void Brighten(int x, int y, Vector4 light)
    {
        if ((uint)x < (uint)Width && (uint)y < (uint)Height)
        {
            var index = IndexOf(x, y);
            _light[index] = Vector4.Max(_light[index], light);
        }
    }

    /// <summary>Lights the tiles in a cone, up to and including the first solid ones.</summary>
    /// <param name="from">Where the beam starts, in tiles.</param>
    /// <param name="angle">Its direction in radians, where 0 is right and a quarter turn is down.</param>
    /// <param name="width">Angle between its edges, in radians.</param>
    /// <param name="length">Distance, in tiles, at which it has faded out.</param>
    /// <param name="light">The light where it starts.</param>
    public void Beam(Vector2 from, float angle, float width, float length, Vector4 light)
    {
        // Neighboring rays are half a tile apart where they end, so they leave no gaps.
        const float Step = 0.5f;
        var rays = Math.Max(1, (int)MathF.Ceiling(width * length / Step));
        for (var i = 0; i <= rays; i++)
        {
            var across = 2f * i / rays - 1;
            var (sin, cos) = MathF.SinCos(angle + across * width / 2);
            var edge = 1 - across * across * across * across;
            for (var distance = 0f; distance < length; distance += Step)
            {
                var x = (int)MathF.Floor(from.X + cos * distance);
                var y = (int)MathF.Floor(from.Y + sin * distance);
                Brighten(x, y, light * (edge * (1 - distance / length)));
                if (IsSolid(x, y))
                {
                    break;
                }
            }
        }
    }

    /// <summary>Spreads the light from every tile to the tiles around it.</summary>
    public void Spread()
    {
        for (var round = 0; round < Rounds; round++)
        {
            for (var y = 0; y < Height; y++)
            {
                for (var x = 0; x < Width; x++)
                {
                    Gather(IndexOf(x, y), -1);
                }
            }

            for (var y = Height - 1; y >= 0; y--)
            {
                for (var x = Width - 1; x >= 0; x--)
                {
                    Gather(IndexOf(x, y), 1);
                }
            }
        }
    }

    private bool IsSolid(int x, int y) => (uint)x < (uint)Width && (uint)y < (uint)Height && _solid[IndexOf(x, y)];

    /// <summary>Takes light from the four neighbors that this pass has already visited.</summary>
    private void Gather(int index, int direction)
    {
        var straight = Vector4.Max(_light[index + direction], _light[index + direction * _stride]);
        var diagonal = Vector4.Max(
            _light[index + direction * (_stride - 1)],
            _light[index + direction * (_stride + 1)]);
        var solid = _solid[index];
        var arriving = Vector4.Max(
            straight * (solid ? SolidStep : OpenStep),
            diagonal * (solid ? SolidDiagonal : OpenDiagonal));
        _light[index] = Vector4.Max(_light[index], arriving);
    }

    private int IndexOf(int x, int y) => (y + 1) * _stride + x + 1;
}
