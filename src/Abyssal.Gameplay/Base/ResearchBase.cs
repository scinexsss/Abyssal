using System.Collections.Generic;
using System.Linq;
using Abyssal.Simulation.World;

namespace Abyssal.Gameplay.Base;

/// <summary>One machine or piece of furniture standing in the world.</summary>
public sealed record Fixture(FixtureDefinition Definition, TileArea Area);

/// <summary>The base as it stands in the world: its structure, its fixtures and its water lock.</summary>
public sealed class ResearchBase
{
    private readonly TileArea _lockShell;

    internal ResearchBase(
        IReadOnlyList<TilePosition> structure, IReadOnlyList<Fixture> fixtures, WaterLock waterLock, TilePosition playerStart)
    {
        Structure = structure;
        Fixtures = fixtures;
        WaterLock = waterLock;
        PlayerStart = playerStart;

        // The chamber with its walls, and the hatches in them. Its contents are managed by the lock.
        _lockShell = waterLock.Chamber.Grow(1);
    }

    /// <summary>Every tile the base takes up: its walls and the air inside, but not its legs.</summary>
    public IReadOnlyList<TilePosition> Structure { get; }

    public IReadOnlyList<Fixture> Fixtures { get; }

    public WaterLock WaterLock { get; }

    /// <summary>The floor tile where a new player stands.</summary>
    public TilePosition PlayerStart { get; }

    public Fixture? FixtureAt(TilePosition tile) => Fixtures.FirstOrDefault(fixture => fixture.Area.Contains(tile));

    public bool IsClimbable(TilePosition tile) =>
        Fixtures.Any(fixture => fixture.Definition.Climbable && fixture.Area.Contains(tile));

    /// <summary>
    /// Whether a tile must stay as it is, because a fixture is in it or stands on it, or because it is
    /// part of the water lock.
    /// </summary>
    public bool IsReserved(TilePosition tile) =>
        _lockShell.Contains(tile)
        || FixtureAt(tile) is not null
        || FixtureAt(tile with { Y = tile.Y - 1 }) is { Definition.Placement: FixturePlacement.Floor };

    /// <summary>Advances the base by one fixed simulation step.</summary>
    public void Advance(double seconds) => WaterLock.Advance(seconds);
}
