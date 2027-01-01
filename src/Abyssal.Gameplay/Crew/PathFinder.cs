using System;
using System.Collections.Generic;
using Abyssal.Gameplay.Base;
using Abyssal.Simulation.World;

namespace Abyssal.Gameplay.Crew;

/// <summary>
/// How a person can get around: walking, climbing ladders and steps of one tile in air, and swimming in
/// every direction in water, which takes a suit. Nobody jumps down more than one tile.
/// </summary>
internal sealed class PathFinder(TileWorld world, ResearchBase researchBase)
{
    private readonly WaterLock _lock = researchBase.WaterLock;

    /// <summary>
    /// Whether there is a way to a tile. It extends the routes only as far as it takes to find out,
    /// because most places are near and the sea is large.
    /// </summary>
    public bool CanReach(RouteMap routes, TilePosition target)
    {
        while (!routes.Reaches(target) && routes.Open.TryDequeue(out var tile))
        {
            if (IsWet(tile))
            {
                ExploreWater(tile, routes);
            }
            else
            {
                ExploreAir(tile, routes);
            }
        }

        return routes.Reaches(target);
    }

    /// <summary>
    /// Whether a person fits in a tile, with the one above it for their head. The water lock is open to
    /// anyone in a suit, because they can work it.
    /// </summary>
    public bool CanEnter(TilePosition tile, bool wearsSuit) =>
        !IsSolid(tile) && !IsSolid(Above(tile)) && (wearsSuit || (!IsWet(tile) && !IsInLock(tile)));

    private void ExploreWater(TilePosition tile, RouteMap routes)
    {
        for (var y = -1; y <= 1; y++)
        {
            for (var x = -1; x <= 1; x++)
            {
                var next = new TilePosition(tile.X + x, tile.Y + y);
                if (!world.Contains(next) || routes.Reaches(next))
                {
                    continue;
                }

                // Cutting a corner needs room on both sides of it.
                var isDiagonal = x != 0 && y != 0;
                if (!isDiagonal
                    || (CanEnter(Beside(tile, x), true) && CanEnter(tile with { Y = next.Y }, true) && IsWet(next)))
                {
                    TryReach(tile, next, routes);
                }
            }
        }
    }

    private void ExploreAir(TilePosition tile, RouteMap routes)
    {
        var below = Below(tile);
        if (!IsSupported(tile) || researchBase.IsClimbable(tile) || researchBase.IsClimbable(below) || IsWet(below))
        {
            TryReach(tile, below, routes);
        }

        if (!IsSupported(tile))
        {
            return;
        }

        if (researchBase.IsClimbable(tile))
        {
            TryReach(tile, Above(tile), routes);
        }

        foreach (var side in (ReadOnlySpan<int>)[-1, 1])
        {
            var beside = Beside(tile, side);
            if (IsSolid(beside))
            {
                // Needs room to rise before stepping onto the block.
                if (!IsSolid(Above(Above(tile))))
                {
                    TryReach(tile, Above(beside), routes);
                }
            }
            else if (IsWet(beside) || IsSupported(beside) || IsSupported(Below(beside)))
            {
                TryReach(tile, beside, routes);
            }
        }
    }

    private void TryReach(TilePosition from, TilePosition tile, RouteMap routes)
    {
        if (world.Contains(tile) && !routes.Reaches(tile) && CanEnter(tile, routes.WearsSuit))
        {
            routes.Add(tile, from);
        }
    }

    private bool IsSupported(TilePosition tile) =>
        IsSolid(Below(tile)) || researchBase.IsClimbable(tile) || researchBase.IsClimbable(Below(tile)) || IsWet(Below(tile));

    /// <summary>The lock's chamber counts as dry, because its floor is the way through at any water level.</summary>
    private bool IsWet(TilePosition tile) =>
        world.Contains(tile) && !IsSolid(tile) && !_lock.Chamber.Contains(tile) && !world[tile].IsDry(world.Materials);

    private bool IsInLock(TilePosition tile) =>
        _lock.Chamber.Contains(tile) || _lock.InnerHatch.Contains(tile) || _lock.OuterHatch.Contains(tile);

    /// <summary>Outside the world counts as solid, because nobody can go there.</summary>
    private bool IsSolid(TilePosition tile) => !world.Contains(tile) || world.SolidAt(tile) is not null;

    private static TilePosition Above(TilePosition tile) => tile with { Y = tile.Y - 1 };

    private static TilePosition Below(TilePosition tile) => tile with { Y = tile.Y + 1 };

    private static TilePosition Beside(TilePosition tile, int side) => tile with { X = tile.X + side };
}

/// <summary>The shortest ways from one tile to the others found so far. It is reused, to save memory.</summary>
internal sealed class RouteMap(int width, int height)
{
    private const int Unreached = -1;

    private readonly int[] _steps = new int[width * height];
    private readonly TilePosition[] _previous = new TilePosition[width * height];

    public TilePosition Origin { get; private set; }

    public bool WearsSuit { get; private set; }

    /// <summary>Tiles that are reached but whose neighbors are not explored yet, nearest first.</summary>
    public Queue<TilePosition> Open { get; } = [];

    public void Start(TilePosition origin, bool wearsSuit)
    {
        Origin = origin;
        WearsSuit = wearsSuit;
        Array.Fill(_steps, Unreached);
        _steps[IndexOf(origin)] = 0;
        Open.Clear();
        Open.Enqueue(origin);
    }

    public void Add(TilePosition tile, TilePosition previous)
    {
        _steps[IndexOf(tile)] = _steps[IndexOf(previous)] + 1;
        _previous[IndexOf(tile)] = previous;
        Open.Enqueue(tile);
    }

    public bool Reaches(TilePosition tile) => _steps[IndexOf(tile)] != Unreached;

    /// <summary>Length of the way to a tile that is reached.</summary>
    public int StepsTo(TilePosition tile) => _steps[IndexOf(tile)];

    /// <summary>The first step on the way to a tile that is reached and is not the origin.</summary>
    public TilePosition FirstStepTo(TilePosition tile)
    {
        while (_previous[IndexOf(tile)] != Origin)
        {
            tile = _previous[IndexOf(tile)];
        }

        return tile;
    }

    private int IndexOf(TilePosition tile) => tile.Y * width + tile.X;
}
