using System;
using System.Collections.Generic;

namespace Abyssal.Simulation.World;

/// <summary>
/// Works out the pressure in a tile, in kilopascals, for a world at rest. Gas pressure follows the
/// ideal gas law. Liquid pressure grows with depth below the surface of the connected body of liquid,
/// so a flooded cave that opens to the sea has the pressure of the sea.
/// </summary>
/// <remarks>
/// Liquid pressure is found for the whole world at once, and again only when it is asked for after
/// a change. Once liquids flow, the flow simulation should own this value.
/// </remarks>
public sealed class TilePressure
{
    private const float Gravity = 9.81f;
    private const float GasConstant = 8.314f;
    private const float PascalsPerKilopascal = 1000;

    private readonly TileWorld _world;
    private readonly float _pressureAtTop;
    private readonly float _temperature;
    private readonly float[] _liquidPressure;
    private readonly LiquidColumn[] _columns;
    private readonly Queue<int> _open = [];
    private long _solvedRevision = -1;

    /// <param name="world">The world to measure.</param>
    /// <param name="pressureAtTop">Pressure, in kilopascals, on liquid that reaches the top row.</param>
    /// <param name="temperature">Temperature of all gas, in kelvin, until heat is simulated.</param>
    public TilePressure(TileWorld world, float pressureAtTop, float temperature)
    {
        _world = world;
        _pressureAtTop = pressureAtTop;
        _temperature = temperature;
        _liquidPressure = new float[world.Width * world.Height];
        _columns = new LiquidColumn[_liquidPressure.Length];
    }

    /// <summary>
    /// The pressure of the tile's liquid or, without liquid, of its gas. It is 0 in a vacuum and
    /// null where solids fill the tile.
    /// </summary>
    public float? At(TilePosition position)
    {
        var tile = _world[position];
        if (tile.Main(MaterialPhase.Liquid, _world.Materials) is null)
        {
            return GasPressure(tile);
        }

        if (_solvedRevision != _world.Revision)
        {
            SolveLiquids();
            _solvedRevision = _world.Revision;
        }

        return _liquidPressure[IndexOf(position)];
    }

    private float? GasPressure(in TileContents tile)
    {
        var open = tile.OpenFraction(_world.Materials);
        if (open < 1e-5f)
        {
            return null;
        }

        var moles = 0f;
        for (var i = 0; i < tile.Count; i++)
        {
            var material = _world.Materials[tile[i].MaterialIndex];
            if (material.Phase == MaterialPhase.Gas)
            {
                moles += tile[i].Mass / material.MolarMass;
            }
        }

        return moles * GasConstant * _temperature / open / PascalsPerKilopascal;
    }

    private void SolveLiquids()
    {
        // Each tile is measured once up front, because spreading looks at every tile several times.
        for (var y = 0; y < _world.Height; y++)
        {
            for (var x = 0; x < _world.Width; x++)
            {
                var position = new TilePosition(x, y);
                _columns[IndexOf(position)] = Measure(_world[position]);
            }
        }

        Array.Fill(_liquidPressure, float.NaN);

        // Tiles are visited from the top row down, so the first unsolved tile of a body is at its surface.
        for (var i = 0; i < _columns.Length; i++)
        {
            if (IsUnsolvedLiquid(i))
            {
                SpreadFrom(i);
            }
        }
    }

    private void SpreadFrom(int start)
    {
        var width = _world.Width;
        var surface = _columns[start];
        _liquidPressure[start] =
            PressureAbove(new TilePosition(start % width, start / width)) + Weight(surface.Density, surface.Height / 2);
        _open.Enqueue(start);

        while (_open.TryDequeue(out var tile))
        {
            var x = tile % width;
            if (x > 0)
            {
                Visit(tile, tile - 1, 0);
            }

            if (x < width - 1)
            {
                Visit(tile, tile + 1, 0);
            }

            if (tile >= width)
            {
                Visit(tile, tile - width, -1);
            }

            if (tile < _columns.Length - width)
            {
                Visit(tile, tile + width, 1);
            }
        }
    }

    private void Visit(int from, int to, int rowsDown)
    {
        if (!IsUnsolvedLiquid(to))
        {
            return;
        }

        var descent = rowsDown + (_columns[from].Height - _columns[to].Height) / 2;
        var density = (_columns[from].Density + _columns[to].Density) / 2;
        _liquidPressure[to] = MathF.Max(0, _liquidPressure[from] + Weight(density, descent));
        _open.Enqueue(to);
    }

    private bool IsUnsolvedLiquid(int tile) => _columns[tile].Height > 0 && float.IsNaN(_liquidPressure[tile]);

    /// <summary>Pressure resting on the surface of a body of liquid.</summary>
    private float PressureAbove(TilePosition surface)
    {
        if (surface.Y == 0)
        {
            return _pressureAtTop;
        }

        return GasPressure(_world[surface]) ?? GasPressure(_world[surface with { Y = surface.Y - 1 }]) ?? 0;
    }

    /// <summary>Finds the liquid in a tile. The height is 0 if there is none.</summary>
    private LiquidColumn Measure(in TileContents tile)
    {
        float mass = 0, volume = 0, solidVolume = 0;
        for (var i = 0; i < tile.Count; i++)
        {
            var part = tile[i];
            var material = _world.Materials[part.MaterialIndex];
            if (material.Phase == MaterialPhase.Liquid)
            {
                mass += part.Mass;
                volume += part.Mass / material.Density;
            }
            else if (material.Phase == MaterialPhase.Solid)
            {
                solidVolume += part.Mass / material.Density;
            }
        }

        // In a mixed tile the liquid sits between the grains, so it stands higher than its volume alone.
        return mass > 0
            ? new LiquidColumn(mass / volume, MathF.Min(1, volume / (1 - solidVolume)))
            : default;
    }

    /// <summary>Pressure, in kilopascals, from the weight of a depth of liquid in meters.</summary>
    public static float Weight(float density, float depth) => density * Gravity * depth / PascalsPerKilopascal;

    private int IndexOf(TilePosition position) => position.Y * _world.Width + position.X;

    private readonly record struct LiquidColumn(float Density, float Height);
}
