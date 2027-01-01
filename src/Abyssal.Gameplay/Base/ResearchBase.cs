using System.Collections.Generic;
using System.Linq;
using Abyssal.Simulation.World;

namespace Abyssal.Gameplay.Base;

/// <summary>The base as it stands in the world: its structure, its fixtures and its water lock.</summary>
public sealed class ResearchBase
{
    private readonly TileArea _lockShell;
    private readonly HashSet<TilePosition> _structure;

    internal ResearchBase(
        IEnumerable<TilePosition> structure, IReadOnlyList<Fixture> fixtures, WaterLock waterLock, BaseAir air,
        Decorations decorations, TilePosition playerStart)
    {
        _structure = [.. structure];
        Fixtures = fixtures;
        WaterLock = waterLock;
        Air = air;
        Decorations = decorations;
        Power = new PowerGrid(fixtures.Select(fixture => fixture.Battery).OfType<Battery>());
        PlayerStart = playerStart;

        // The chamber with its walls, and the hatches in them. Its contents are managed by the lock.
        _lockShell = waterLock.Chamber.Grow(1);
    }

    /// <summary>Every tile the base takes up: its walls and the air inside, but not its supports.</summary>
    public IReadOnlyCollection<TilePosition> Structure => _structure;

    public IReadOnlyList<Fixture> Fixtures { get; }

    public WaterLock WaterLock { get; }

    public BaseAir Air { get; }

    public Decorations Decorations { get; }

    public PowerGrid Power { get; }

    /// <summary>The floor tile where a new player stands.</summary>
    public TilePosition PlayerStart { get; }

    public bool IsInside(TilePosition tile) => _structure.Contains(tile);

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
    public void Advance(double seconds)
    {
        WaterLock.Advance(seconds);
        foreach (var fixture in Fixtures)
        {
            fixture.Reactor?.Advance(Power, seconds);
            fixture.OxygenSynthesizer?.Advance(Power, Air, seconds);
            fixture.PlantPot?.Advance(seconds);
        }

        Power.Advance(seconds);
        Air.Advance(seconds);
    }
}
