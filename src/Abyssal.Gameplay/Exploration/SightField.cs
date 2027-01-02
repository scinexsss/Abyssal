using System;
using System.Numerics;

namespace Abyssal.Gameplay.Exploration;

/// <summary>
/// Works out how much of each tile in a rectangle can be seen from one point, from 0 to 1. Each open
/// tile takes its share from the two tiles before it on the line to the eye, weighted by where the line
/// passes between them. That visits every tile once, whatever the distance, and gives shadows a soft edge.
/// </summary>
public sealed class SightField
{
    // Shares between these are the soft edge of a shadow. Without limits it would widen with distance.
    private const float HiddenBelow = 0.25f;
    private const float ClearAbove = 0.75f;

    // How much a blocked tile shows when only its blocked neighbors can be seen.
    private const float DeeperShare = 0.45f;

    // A border of unseen tiles around the rectangle saves checking for its edges.
    private readonly float[] _passing;
    private readonly float[] _seen;
    private readonly bool[] _blocked;
    private readonly int _stride;

    public SightField(int width, int height)
    {
        Width = width;
        Height = height;
        _stride = width + 2;
        _passing = new float[_stride * (height + 2)];
        _seen = new float[_passing.Length];
        _blocked = new bool[_passing.Length];
    }

    public int Width { get; }

    public int Height { get; }

    /// <summary>How much of a tile can be seen.</summary>
    public float this[int x, int y] => _seen[IndexOf(x, y)];

    /// <summary>Sets whether a tile hides what is behind it.</summary>
    public void SetBlocked(int x, int y, bool isBlocked) => _blocked[IndexOf(x, y)] = isBlocked;

    /// <summary>Looks around from a point, in tiles, inside the rectangle. Blocked tiles stay unseen until <see cref="ShowSurfaces"/>.</summary>
    public void LookFrom(Vector2 eye)
    {
        var eyeX = Math.Clamp((int)MathF.Floor(eye.X), 0, Width - 1);
        var eyeY = Math.Clamp((int)MathF.Floor(eye.Y), 0, Height - 1);

        // Going outward from the eye, the tiles before each one are always done first.
        for (var y = eyeY; y >= 0; y--)
        {
            LookAlongRow(eye, eyeX, eyeY, y);
        }

        for (var y = eyeY + 1; y < Height; y++)
        {
            LookAlongRow(eye, eyeX, eyeY, y);
        }
    }

    /// <summary>Makes an open tile at least this visible, for example because it is remembered.</summary>
    public void Raise(int x, int y, float share)
    {
        ref var seen = ref _seen[IndexOf(x, y)];
        seen = Math.Max(seen, share);
    }

    /// <summary>
    /// Shows blocked tiles as well as the open tiles beside them, and a little of those behind. Following
    /// the line to the eye instead would hide a floor that is seen at a shallow angle.
    /// </summary>
    public void ShowSurfaces()
    {
        ShowBlocked(besideBlocked: false, share: 1);
        ShowBlocked(besideBlocked: true, share: DeeperShare);
    }

    private void LookAlongRow(Vector2 eye, int eyeX, int eyeY, int y)
    {
        for (var x = eyeX; x >= 0; x--)
        {
            LookAt(eye, eyeX, eyeY, x, y);
        }

        for (var x = eyeX + 1; x < Width; x++)
        {
            LookAt(eye, eyeX, eyeY, x, y);
        }
    }

    private void LookAt(Vector2 eye, int eyeX, int eyeY, int x, int y)
    {
        var index = IndexOf(x, y);
        var towardX = Math.Sign(eyeX - x);
        var towardY = Math.Sign(eyeY - y) * _stride;
        float share;
        if (towardX == 0 && towardY == 0)
        {
            share = 1;
        }
        else if (towardX == 0 || towardY == 0)
        {
            share = _passing[index + towardX + towardY];
        }
        else
        {
            var across = MathF.Abs(x + 0.5f - eye.X);
            var down = MathF.Abs(y + 0.5f - eye.Y);
            var diagonal = _passing[index + towardX + towardY];
            share = across >= down
                ? float.Lerp(_passing[index + towardX], diagonal, down / across)
                : float.Lerp(_passing[index + towardY], diagonal, across / down);
        }

        // The eye's own tile never hides the rest, so that a person inside a block is not blind.
        var isOpen = !_blocked[index] || (towardX == 0 && towardY == 0);
        _passing[index] = isOpen ? share : 0;
        var clear = Math.Clamp((share - HiddenBelow) / (ClearAbove - HiddenBelow), 0, 1);
        _seen[index] = isOpen ? clear : 0;
    }

    private void ShowBlocked(bool besideBlocked, float share)
    {
        for (var y = 0; y < Height; y++)
        {
            for (var x = 0; x < Width; x++)
            {
                var index = IndexOf(x, y);
                if (!_blocked[index] || (besideBlocked && _seen[index] > 0))
                {
                    continue;
                }

                var best = 0f;
                for (var row = index - _stride; row <= index + _stride; row += _stride)
                {
                    for (var neighbor = row - 1; neighbor <= row + 1; neighbor++)
                    {
                        // In the second round, a full share tells surfaces from tiles that this round has shown.
                        if (_blocked[neighbor] == besideBlocked && (!besideBlocked || _seen[neighbor] > DeeperShare))
                        {
                            best = Math.Max(best, _seen[neighbor]);
                        }
                    }
                }

                _seen[index] = Math.Max(_seen[index], best * share);
            }
        }
    }

    private int IndexOf(int x, int y) => (y + 1) * _stride + x + 1;
}
