using System;
using System.Collections.Generic;
using System.Linq;
using Abyssal.Simulation.World;

namespace Abyssal.Gameplay.Base;

/// <summary>A support between the underside of structure and the ground.</summary>
/// <param name="Top">The structural tile that it holds.</param>
/// <param name="GroundRow">Row of the ground that carries it, or null when nothing within reach does.</param>
/// <param name="FootingRow">The lowest row that its footing must cover to leave no gap on a slope.</param>
/// <param name="PileRow">The last row of ground that its pile goes into.</param>
public readonly record struct Support(TilePosition Top, int? GroundRow, int FootingRow, int PileRow)
{
    public bool IsGrounded => GroundRow is not null;

    /// <summary>Number of open rows between the structure and the ground.</summary>
    public int Span => (GroundRow ?? Top.Y + 1) - Top.Y - 1;
}

/// <summary>
/// Works out which supports the structure in a world needs, from what is really below it. Supports only
/// show how structure stands: they block nobody and carry no load.
/// </summary>
public sealed class Foundations
{
    private readonly FoundationSettings _settings;
    private readonly TileWorld _world;
    private readonly Func<TilePosition, bool> _isRoom;
    private readonly HashSet<TilePosition> _undersides = [];
    private readonly List<Support> _supports = [];
    private readonly List<(Support Left, Support Right)> _braces = [];

    /// <param name="settings">How supports are laid out.</param>
    /// <param name="world">The world to read.</param>
    /// <param name="isRoom">Whether an open tile belongs to a room, where no support may stand.</param>
    public Foundations(FoundationSettings settings, TileWorld world, Func<TilePosition, bool> isRoom)
    {
        _settings = settings;
        _world = world;
        _isRoom = isRoom;
    }

    /// <summary>Every support, from the lowest structure up. Some may have no ground to stand on.</summary>
    public IReadOnlyList<Support> Supports => _supports;

    /// <summary>Neighbors that are braced against each other.</summary>
    public IReadOnlyList<(Support Left, Support Right)> Braces => _braces;

    /// <summary>
    /// Takes in changed tiles and works out the supports again. The cost depends on the size of the
    /// structure and not on that of the world.
    /// </summary>
    public void Update(IEnumerable<TilePosition> changes)
    {
        foreach (var tile in changes)
        {
            UpdateUnderside(tile);
            UpdateUnderside(tile with { Y = tile.Y - 1 });
        }

        _supports.Clear();
        _braces.Clear();
        var tops = _undersides.Where(IsAboveGround).OrderByDescending(tile => tile.Y).ThenBy(tile => tile.X).ToArray();
        for (var start = 0; start < tops.Length;)
        {
            var end = start + 1;
            while (end < tops.Length && tops[end].Y == tops[start].Y && tops[end].X == tops[end - 1].X + 1)
            {
                end++;
            }

            SupportStretch(tops[start], end - start);
            start = end;
        }
    }

    private void UpdateUnderside(TilePosition tile)
    {
        var below = tile with { Y = tile.Y + 1 };
        if (_world.Contains(tile) && _world.Contains(below)
            && _world.SolidAt(tile) is { IsStructural: true } && IsOpen(below))
        {
            _undersides.Add(tile);
        }
        else
        {
            _undersides.Remove(tile);
        }
    }

    /// <summary>Supports stand in fixed columns of the world, so that building on does not move them.</summary>
    private void SupportStretch(TilePosition first, int width)
    {
        var inset = Math.Min(_settings.EndInset, (width - 1) / 2);
        var left = first.X + inset;
        var right = first.X + width - 1 - inset;
        var start = _supports.Count;
        AddSupport(left);
        for (var x = left + 1; x < right; x++)
        {
            // Two supports closer than half the usual distance would only crowd each other.
            if (x % _settings.Spacing == 0 && (x - left) * 2 >= _settings.Spacing && (right - x) * 2 >= _settings.Spacing)
            {
                AddSupport(x);
            }
        }

        if (right > left)
        {
            AddSupport(right);
        }

        for (var i = start + 1; i < _supports.Count; i++)
        {
            if (CanBrace(_supports[i - 1], _supports[i]))
            {
                _braces.Add((_supports[i - 1], _supports[i]));
            }
        }

        // Lower structure comes first, so what is above it shares its supports instead of crowding them.
        void AddSupport(int x)
        {
            if (!_supports.Exists(other => Math.Abs(other.Top.X - x) < _settings.FootingWidth))
            {
                _supports.Add(SupportUnder(new(x, first.Y)));
            }
        }
    }

    private Support SupportUnder(TilePosition top)
    {
        var deepest = Math.Min(_world.Height - 1, top.Y + _settings.Reach + 1);
        for (var y = top.Y + 1; y <= deepest; y++)
        {
            if (!IsFirm(top.X, y))
            {
                continue;
            }

            var footing = y;
            foreach (var x in (ReadOnlySpan<int>)[top.X - 1, top.X + 1])
            {
                var row = y;
                while (row < y + _settings.FootingDepth && _world.Contains(new(x, row)) && !IsGround(new(x, row)))
                {
                    row++;
                }

                footing = Math.Max(footing, row);
            }

            return new Support(top, y, footing, y + _settings.Embedment - 1);
        }

        return new Support(top, null, top.Y, top.Y);
    }

    /// <summary>Whether ground starts here that is thick enough for a pile. A thin ledge is not.</summary>
    private bool IsFirm(int x, int y)
    {
        for (var depth = 0; depth < _settings.Embedment; depth++)
        {
            // The ground goes on below the world.
            if (y + depth < _world.Height && !IsGround(new(x, y + depth)))
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>Whether what is below an underside is the open, and not more of the structure.</summary>
    private bool IsAboveGround(TilePosition top)
    {
        for (var y = top.Y + 1; y < _world.Height; y++)
        {
            var tile = new TilePosition(top.X, y);
            if (_world.SolidAt(tile) is { } solid)
            {
                return !solid.IsStructural;
            }

            if (_isRoom(tile))
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>Braces need height to be of use, and nothing in their way.</summary>
    private bool CanBrace(Support left, Support right)
    {
        if (!left.IsGrounded || !right.IsGrounded || Math.Min(left.Span, right.Span) < _settings.BraceSpan
            || right.Top.X - left.Top.X > _settings.Spacing * 3 / 2)
        {
            return false;
        }

        var width = right.Top.X - left.Top.X;
        for (var step = 1; step < width; step++)
        {
            var share = (double)step / width;
            var falling = left.Top.Y + 1 + (int)((right.Span - 1) * share);
            var rising = left.Top.Y + 1 + (int)((left.Span - 1) * (1 - share));
            if (!IsOpen(new(left.Top.X + step, falling)) || !IsOpen(new(left.Top.X + step, rising)))
            {
                return false;
            }
        }

        return true;
    }

    private bool IsGround(TilePosition tile) => _world.SolidAt(tile) is { IsStructural: false };

    private bool IsOpen(TilePosition tile) => _world.SolidAt(tile) is null && !_isRoom(tile);
}
