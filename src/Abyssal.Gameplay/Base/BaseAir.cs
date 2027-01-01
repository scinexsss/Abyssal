using System;
using System.Collections.Generic;
using System.Linq;
using Abyssal.Simulation.World;

namespace Abyssal.Gameplay.Base;

/// <summary>
/// The oxygen in the base's rooms. Gas does not flow between tiles yet, so this mixes the rooms evenly,
/// as ventilation would. The tiles hold the oxygen. Small changes are collected here first, because
/// every changed tile has to be drawn and lit again. The gas simulation should replace this.
/// </summary>
public sealed class BaseAir
{
    private const double SecondsBetweenChecks = 1;

    // The tiles are updated once the collected change is this share of the full amount.
    private const double SmallestUpdate = 0.01;

    private readonly TileWorld _world;
    private readonly TileMaterial _oxygen;
    private readonly TilePosition[] _tiles;
    private double _inTiles;
    private double _collected;
    private double _secondsUntilCheck;

    internal BaseAir(TileWorld world, TileMaterial oxygen, IEnumerable<TilePosition> tiles)
    {
        _world = world;
        _oxygen = oxygen;
        _tiles = tiles.ToArray();
        Measure();
        FullOxygenKilograms = OxygenKilograms;
    }

    public double OxygenKilograms => _inTiles + _collected;

    /// <summary>The amount that the base started with, and that the synthesizer maintains.</summary>
    public double FullOxygenKilograms { get; }

    public double OxygenPerTile => OxygenKilograms / _tiles.Length;

    /// <summary>Removes up to the given oxygen and returns how much there was.</summary>
    internal double TakeOxygen(double kilograms)
    {
        var taken = Math.Min(kilograms, OxygenKilograms);
        _collected -= taken;
        return taken;
    }

    internal void AddOxygen(double kilograms) => _collected += kilograms;

    internal void Advance(double seconds)
    {
        _secondsUntilCheck -= seconds;
        if (_secondsUntilCheck > 0)
        {
            return;
        }

        _secondsUntilCheck += SecondsBetweenChecks;
        var openTiles = Measure();
        if (openTiles > 0 && Math.Abs(_collected) >= SmallestUpdate * FullOxygenKilograms)
        {
            Mix(openTiles);
        }
    }

    /// <summary>Adds up the oxygen again, because blocks may have been placed, and counts the tiles with air.</summary>
    private int Measure()
    {
        var openTiles = 0;
        _inTiles = 0;
        foreach (var tile in _tiles)
        {
            if (_world[tile].IsDry(_world.Materials))
            {
                _inTiles += _world[tile].MassOf(_oxygen);
                openTiles++;
            }
        }

        return openTiles;
    }

    private void Mix(int openTiles)
    {
        var oxygenPerTile = (float)Math.Max(0, OxygenKilograms / openTiles);
        foreach (var tile in _tiles)
        {
            if (_world[tile].IsDry(_world.Materials))
            {
                _world[tile] = _world[tile].With(_oxygen, oxygenPerTile);
            }
        }

        _collected = 0;
        Measure();
    }
}
