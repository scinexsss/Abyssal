using System;
using System.Collections.Generic;
using System.Linq;
using Abyssal.Gameplay.Base;
using Abyssal.Gameplay.Player;
using Abyssal.Simulation.World;

namespace Abyssal.Gameplay.Crew;

/// <summary>The research base and the sea around it, as the crew use them.</summary>
internal sealed class BaseCrewWorld : ICrewWorld
{
    private const string Oxygen = "oxygen";

    // Routes are kept this long, because finding them again for every step of every member is slow.
    // Each step checks that its tile is still free, so an outdated route only costs a detour.
    private const double SecondsToKeepRoutes = 1;

    private readonly TileWorld _world;
    private readonly ResearchBase _base;
    private readonly Breathing _breathing;
    private readonly LockOperator _lock;
    private readonly PathFinder _pathFinder;
    private readonly Fixture? _locker;
    private readonly Fixture? _refillStation;
    private readonly double _kilogramsPerPoint;
    private readonly Dictionary<CrewMember, TimedRoutes> _routes = [];
    private readonly TimedRoutes _routesFromLocker;
    private double _clock;

    public BaseCrewWorld(
        CrewDefinitions definitions,
        PlayerSettings settings,
        TileWorld world,
        ResearchBase researchBase,
        Breathing breathing,
        LockOperator lockOperator)
    {
        _world = world;
        _base = researchBase;
        _breathing = breathing;
        _lock = lockOperator;
        _pathFinder = new PathFinder(world, researchBase);
        _locker = researchBase.Fixtures.FirstOrDefault(fixture => fixture.Definition.Use == FixtureUse.SuitLocker);
        _refillStation = researchBase.Fixtures.FirstOrDefault(fixture => fixture.Definition.SuitRefill is not null);
        _routesFromLocker = NewRoutes();

        // Crew breathe as much as the player's character: what their need loses in a second is one breath.
        var oxygen = definitions.Needs.Single(need => need.Id == Oxygen);
        _kilogramsPerPoint = settings.BreathKilogramsPerSecond / oxygen.DepletionPerSecond;
    }

    public void Advance(IReadOnlyList<CrewMember> members, double seconds)
    {
        _clock += seconds;
        foreach (var member in members)
        {
            if (member is { IsAlive: true, WearsSuit: true } && _refillStation is { } station
                && station.Area.Contains(member.Position))
            {
                member.Suit.Refill(station.Definition.SuitRefill!, _base.Power, seconds);
            }
        }
    }

    public int? PathLength(CrewMember member, TilePosition to)
    {
        var routes = RoutesFrom(member);
        return _pathFinder.CanReach(routes, to) ? routes.StepsTo(to)
            : CanFetchSuitFor(member, to, out var locker) ? routes.StepsTo(locker) + _routesFromLocker.Map.StepsTo(to)
            : null;
    }

    public StepResult TryStep(CrewMember member, TilePosition to, out TilePosition next)
    {
        next = member.Position;
        var routes = ChangeClothes(member, to);
        var target = _pathFinder.CanReach(routes, to) ? to : CanFetchSuitFor(member, to, out var locker) ? locker : (TilePosition?)null;
        if (target is null)
        {
            return StepResult.Blocked;
        }

        next = routes.FirstStepTo(target.Value);
        if (!_pathFinder.CanEnter(next, member.WearsSuit))
        {
            _routes.Remove(member);
            return StepResult.Blocked;
        }

        return IsOpen(member, next) ? StepResult.Go : StepResult.Wait;
    }

    public bool IsUnderwater(TilePosition position) => !_world[position].IsDry(_world.Materials);

    public TilePosition? FindSource(string needId, CrewMember member, IReadOnlySet<TilePosition> taken)
    {
        var places = needId == Oxygen ? FindAir() : FindSupplies(needId, member).Where(place => !taken.Contains(place));
        TilePosition? best = null;
        var shortest = int.MaxValue;
        foreach (var place in places)
        {
            if (PathLength(member, place) is { } length && length < shortest)
            {
                best = place;
                shortest = length;
            }
        }

        return best;
    }

    public double Take(string needId, CrewMember member, double amount)
    {
        if (needId == Oxygen)
        {
            return _breathing.Take(member.Position, member.Suit, amount * _kilogramsPerPoint) / _kilogramsPerPoint;
        }

        return FindSupplies(needId, member).Contains(member.Position) ? amount : 0;
    }

    /// <summary>The tile where someone stands to use a fixture: the middle of its lowest row.</summary>
    public static TilePosition PlaceAt(Fixture fixture) =>
        new(fixture.Area.X + fixture.Area.Width / 2, fixture.Area.Bottom - 1);

    private IEnumerable<TilePosition> FindAir()
    {
        if (_breathing.IsBaseBreathable && _locker is not null)
        {
            yield return PlaceAt(_locker);
        }

        if (_base.Power.Kilojoules > 0 && _refillStation is not null)
        {
            yield return PlaceAt(_refillStation);
        }
    }

    private IEnumerable<TilePosition> FindSupplies(string needId, CrewMember member)
    {
        var personalPlaces = 0;
        foreach (var fixture in _base.Fixtures)
        {
            if (fixture.Definition.CrewSupply is not { } supply || !supply.Needs.Contains(needId))
            {
                continue;
            }

            foreach (var column in supply.Places)
            {
                // Members are numbered from 1 and take the places of their own in that order.
                if (!supply.IsPersonal || ++personalPlaces == member.Id)
                {
                    yield return new TilePosition(fixture.Area.X + column, fixture.Area.Bottom - 1);
                }
            }
        }
    }

    /// <summary>
    /// At the locker, puts a suit on for a way that needs one and hangs it up for one that does not.
    /// Returns the routes that the member then has.
    /// </summary>
    private RouteMap ChangeClothes(CrewMember member, TilePosition to)
    {
        var routes = RoutesFrom(member);
        if (_locker is null || !_locker.Area.Contains(member.Position))
        {
            return routes;
        }

        if (member.WearsSuit)
        {
            if (_pathFinder.CanReach(Update(_routesFromLocker, member.Position, wearsSuit: false), to))
            {
                member.Suit.TakeOff(_base.Air);
            }
        }
        else if (!_pathFinder.CanReach(routes, to) && CanFetchSuitFor(member, to, out _))
        {
            member.Suit.PutOn();
        }

        return RoutesFrom(member);
    }

    /// <summary>Whether someone without a suit could get to a tile by fetching one on the way.</summary>
    private bool CanFetchSuitFor(CrewMember member, TilePosition to, out TilePosition locker)
    {
        locker = default;
        if (member.WearsSuit || _locker is null)
        {
            return false;
        }

        locker = PlaceAt(_locker);
        return _pathFinder.CanReach(RoutesFrom(member), locker)
            && _pathFinder.CanReach(Update(_routesFromLocker, locker, wearsSuit: true), to);
    }

    private bool IsOpen(CrewMember member, TilePosition next)
    {
        var waterLock = _base.WaterLock;
        return waterLock.InnerHatch.Contains(next) ? _lock.TryOpen(member, outerHatch: false)
            : !waterLock.OuterHatch.Contains(next) || _lock.TryOpen(member, outerHatch: true);
    }

    private RouteMap RoutesFrom(CrewMember member)
    {
        if (!_routes.TryGetValue(member, out var routes))
        {
            _routes[member] = routes = NewRoutes();
        }

        return Update(routes, member.Position, member.WearsSuit);
    }

    private RouteMap Update(TimedRoutes routes, TilePosition from, bool wearsSuit)
    {
        if (_clock >= routes.ExpiresAt || routes.Map.Origin != from || routes.Map.WearsSuit != wearsSuit)
        {
            routes.Map.Start(from, wearsSuit);
            routes.ExpiresAt = _clock + SecondsToKeepRoutes;
        }

        return routes.Map;
    }

    private TimedRoutes NewRoutes() => new(new RouteMap(_world.Width, _world.Height));

    private sealed class TimedRoutes(RouteMap map)
    {
        public RouteMap Map { get; } = map;

        public double ExpiresAt { get; set; } = double.NegativeInfinity;
    }
}
