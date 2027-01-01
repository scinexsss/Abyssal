using System;
using System.Collections.Generic;
using System.Numerics;
using Abyssal.Gameplay.Base;
using Abyssal.Simulation.World;

namespace Abyssal.Gameplay.Wildlife;

/// <summary>
/// The fish and wild plants around the base. Caught fish are replaced after a while, somewhere out of
/// the player's sight. A plant that loses its ground or its room is gone for good.
/// </summary>
public sealed class OceanLife
{
    private const int TriesPerPlace = 40;
    private const double SecondsBetweenTries = 1;

    // How far away, and how long, a fish swims to one place before it picks the next.
    private const float GoalDistance = 9;
    private const double LongestSwimSeconds = 12;

    private readonly TileWorld _world;
    private readonly ResearchBase _base;
    private readonly WildlifeDefinitions _definitions;
    private readonly Random _random;
    private readonly List<Fish> _fish = [];
    private readonly List<WildPlant> _plants = [];
    private readonly List<(FishSpecies Species, double Seconds)> _missing = [];
    private long _checkedRevision;

    public OceanLife(WildlifeDefinitions definitions, TileWorld world, ResearchBase researchBase)
    {
        _definitions = definitions;
        _world = world;
        _base = researchBase;
        _random = new Random(definitions.Seed);
        PlacePlants();
        foreach (var species in definitions.Fish)
        {
            for (var i = 0; i < species.Count; i++)
            {
                if (!TryAddFish(species, awayFrom: null))
                {
                    _missing.Add((species, 0));
                }
            }
        }

        _checkedRevision = world.Revision;
    }

    /// <summary>Raised when a fish appears.</summary>
    public event Action<Fish>? FishAdded;

    /// <summary>Raised when a fish is caught or loses its water.</summary>
    public event Action<Fish>? FishRemoved;

    public event Action<WildPlant>? PlantRemoved;

    public IReadOnlyList<Fish> Fish => _fish;

    public IReadOnlyList<WildPlant> Plants => _plants;

    /// <summary>Takes a fish out of the world. Returns false when it is no longer there.</summary>
    public bool Remove(Fish fish)
    {
        if (!_fish.Remove(fish))
        {
            return false;
        }

        _missing.Add((fish.Species, fish.Species.RespawnSeconds));
        FishRemoved?.Invoke(fish);
        return true;
    }

    /// <summary>Advances everything by one fixed simulation step.</summary>
    /// <param name="player">The middle of the player's character, in tiles.</param>
    /// <param name="isSwimming">Whether the player is in the water, where fish notice them.</param>
    /// <param name="seconds">Length of the step.</param>
    public void Advance(Vector2 player, bool isSwimming, double seconds)
    {
        if (_checkedRevision != _world.Revision)
        {
            RemoveWithoutRoom();
            _checkedRevision = _world.Revision;
        }

        foreach (var plant in _plants)
        {
            plant.Plant.Advance(seconds);
        }

        foreach (var fish in _fish)
        {
            fish.Advance(this, isSwimming ? player : null, (float)seconds);
        }

        ReplaceMissing(player, seconds);
    }

    /// <summary>Whether a fish can be at a point. The inside of the base does not count, even when flooded.</summary>
    internal bool IsOpenWater(Vector2 point)
    {
        var tile = new TilePosition((int)MathF.Floor(point.X), (int)MathF.Floor(point.Y));
        return _world.Contains(tile) && IsOpenWater(tile);
    }

    /// <summary>Picks where a fish swims next, and how long it may take.</summary>
    internal (Vector2 Goal, double Seconds) ChooseGoal(Fish fish)
    {
        var angle = _random.NextSingle() * MathF.Tau;
        var distance = GoalDistance * (0.3f + 0.7f * _random.NextSingle());

        // Fish swim mostly level.
        var goal = fish.Position + new Vector2(MathF.Cos(angle), MathF.Sin(angle) * 0.4f) * distance;
        var left = (float)_definitions.EdgeMargin;
        goal.X = Math.Clamp(goal.X, left, _world.Width - left - 1);
        var ground = _world.GroundRow((int)goal.X);
        var highest = Math.Max(0.5f, ground - fish.Species.HighestAboveGround);
        goal.Y = Math.Clamp(goal.Y, highest, Math.Max(highest, ground - fish.Species.Height));
        return (goal, LongestSwimSeconds * (0.4 + 0.6 * _random.NextDouble()));
    }

    private bool IsOpenWater(TilePosition tile) =>
        !_base.IsInside(tile)
        && _world.SolidAt(tile) is null
        && _world[tile].FractionOf(MaterialPhase.Liquid, _world.Materials) >= 0.5f;

    private int RandomColumn() => _random.Next(_definitions.EdgeMargin, _world.Width - _definitions.EdgeMargin);

    private bool TryAddFish(FishSpecies species, Vector2? awayFrom)
    {
        for (var i = 0; i < TriesPerPlace; i++)
        {
            var x = RandomColumn();
            var tile = new TilePosition(x, _world.GroundRow(x) - _random.Next(1, species.HighestAboveGround + 1));
            var position = new Vector2(tile.X + 0.5f, tile.Y + 0.5f);
            if (!_world.Contains(tile)
                || !IsOpenWater(tile)
                || (awayFrom is { } player && Vector2.Distance(player, position) < _definitions.RespawnDistance))
            {
                continue;
            }

            var fish = new Fish(species, position);
            _fish.Add(fish);
            FishAdded?.Invoke(fish);
            return true;
        }

        return false;
    }

    private void ReplaceMissing(Vector2 player, double seconds)
    {
        for (var i = _missing.Count - 1; i >= 0; i--)
        {
            var (species, left) = _missing[i];
            left -= seconds;
            if (left > 0)
            {
                _missing[i] = (species, left);
            }
            else if (TryAddFish(species, player))
            {
                _missing.RemoveAt(i);
            }
            else
            {
                _missing[i] = (species, SecondsBetweenTries);
            }
        }
    }

    private void PlacePlants()
    {
        var taken = new HashSet<int>();
        foreach (var species in _definitions.Plants)
        {
            for (var i = 0; i < species.Count; i++)
            {
                for (var tries = 0; tries < TriesPerPlace; tries++)
                {
                    var x = RandomColumn();
                    var tile = new TilePosition(x, _world.GroundRow(x) - 1);
                    if (HasRoom(species, tile) && taken.Add(x))
                    {
                        _plants.Add(new WildPlant(species, tile));
                        break;
                    }
                }
            }
        }
    }

    /// <summary>Whether a plant has natural ground under it and enough open water above.</summary>
    private bool HasRoom(WildPlantSpecies species, TilePosition tile)
    {
        var ground = tile with { Y = tile.Y + 1 };
        if (!_world.Contains(ground) || _world.SolidAt(ground) is not { IsStructural: false })
        {
            return false;
        }

        for (var y = tile.Y; y > tile.Y - species.Height; y--)
        {
            var above = tile with { Y = y };
            if (!_world.Contains(above) || !IsOpenWater(above))
            {
                return false;
            }
        }

        return true;
    }

    private void RemoveWithoutRoom()
    {
        for (var i = _plants.Count - 1; i >= 0; i--)
        {
            var plant = _plants[i];
            if (!HasRoom(plant.Species, plant.Tile))
            {
                _plants.RemoveAt(i);
                PlantRemoved?.Invoke(plant);
            }
        }

        for (var i = _fish.Count - 1; i >= 0; i--)
        {
            if (!IsOpenWater(_fish[i].Position))
            {
                Remove(_fish[i]);
            }
        }
    }
}
