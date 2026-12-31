using System;
using System.Linq;
using Abyssal.Simulation.World;

namespace Abyssal.Gameplay.Base;

public enum WaterLockState
{
    /// <summary>Full of air, with the inner hatch open.</summary>
    Dry,
    Filling,

    /// <summary>Full of water, with the outer hatch open.</summary>
    Flooded,
    Draining,
}

/// <summary>
/// The chamber between the base and the sea. At most one hatch is ever open. The air is pumped into
/// a tank while the chamber floods and comes back when it drains. Water is exchanged with the
/// open sea, which is treated as endless.
/// </summary>
public sealed class WaterLock
{
    private readonly TileWorld _world;
    private readonly TileMaterial _water;
    private readonly double _cycleSeconds;
    private readonly TilePosition[] _tiles;
    private readonly TileContents[] _air;
    private double _waterLevel;

    internal WaterLock(
        TileWorld world, TileMaterial water, TileArea chamber, TileArea innerHatch, TileArea outerHatch, double cycleSeconds)
    {
        _world = world;
        _water = water;
        _cycleSeconds = cycleSeconds;
        _tiles = chamber.Tiles().ToArray();
        _air = new TileContents[_tiles.Length];
        Chamber = chamber;
        InnerHatch = innerHatch;
        OuterHatch = outerHatch;
    }

    public TileArea Chamber { get; }

    public TileArea InnerHatch { get; }

    public TileArea OuterHatch { get; }

    public WaterLockState State { get; private set; }

    public bool IsInnerHatchOpen => State == WaterLockState.Dry;

    public bool IsOuterHatchOpen => State == WaterLockState.Flooded;

    /// <summary>
    /// Starts to flood a dry lock or drain a flooded one, which closes the open hatch. Returns false
    /// while the lock is already changing.
    /// </summary>
    public bool TryCycle()
    {
        switch (State)
        {
            case WaterLockState.Dry:
                for (var i = 0; i < _tiles.Length; i++)
                {
                    _air[i] = _world[_tiles[i]];
                }

                State = WaterLockState.Filling;
                return true;
            case WaterLockState.Flooded:
                State = WaterLockState.Draining;
                return true;
            default:
                return false;
        }
    }

    internal void Advance(double seconds)
    {
        if (State is WaterLockState.Dry or WaterLockState.Flooded)
        {
            return;
        }

        var change = seconds / _cycleSeconds;
        _waterLevel = Math.Clamp(_waterLevel + (State == WaterLockState.Filling ? change : -change), 0, 1);
        for (var i = 0; i < _tiles.Length; i++)
        {
            SetWater(i);
        }

        if (_waterLevel >= 1)
        {
            State = WaterLockState.Flooded;
        }
        else if (_waterLevel <= 0)
        {
            State = WaterLockState.Dry;
        }
    }

    /// <summary>Fills one tile up to the water level, and gives it the air that fits in the rest.</summary>
    private void SetWater(int index)
    {
        var rowsBelow = Chamber.Bottom - 1 - _tiles[index].Y;
        var water = (float)Math.Clamp(_waterLevel * Chamber.Height - rowsBelow, 0, 1);
        if (water == _world[_tiles[index]].MassOf(_water) / _water.Density)
        {
            return;
        }

        var contents = default(TileContents);
        if (water > 0)
        {
            contents.TryAdd(_water, water * _water.Density);
        }

        for (var part = 0; part < _air[index].Count && water < 1; part++)
        {
            var gas = _air[index][part];
            contents.TryAdd(_world.Materials[gas.MaterialIndex], gas.Mass * (1 - water));
        }

        _world[_tiles[index]] = contents;
    }
}
