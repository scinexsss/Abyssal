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
    private readonly Queue<TilePosition> _open = [];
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
        Array.Fill(_liquidPressure, float.NaN);

        // Rows are visited from the top, so the first unsolved tile of a body is at its surface.
        for (var y = 0; y < _world.Height; y++)
        {
            for (var x = 0; x < _world.Width; x++)
            {
                var position = new TilePosition(x, y);
                if (float.IsNaN(_liquidPressure[IndexOf(position)]) && TryMeasure(position, out var surface))
                {
                    SpreadFrom(position, surface);
                }
            }
        }
    }

    private void SpreadFrom(TilePosition start, LiquidColumn surface)
    {
        _liquidPressure[IndexOf(start)] =
            PressureAbove(start) + Weight(surface.Density, surface.Height / 2);
        _open.Enqueue(start);

        while (_open.TryDequeue(out var position))
        {
            TryMeasure(position, out var column);
            var pressure = _liquidPressure[IndexOf(position)];
            Visit(position with { X = position.X - 1 });
            Visit(position with { X = position.X + 1 });
            Visit(position with { Y = position.Y - 1 });
            Visit(position with { Y = position.Y + 1 });

            void Visit(TilePosition next)
            {
                if (!_world.Contains(next)
                    || !float.IsNaN(_liquidPressure[IndexOf(next)])
                    || !TryMeasure(next, out var nextColumn))
                {
                    return;
                }

                var descent = next.Y - position.Y + (column.Height - nextColumn.Height) / 2;
                var density = (column.Density + nextColumn.Density) / 2;
                _liquidPressure[IndexOf(next)] = MathF.Max(0, pressure + Weight(density, descent));
                _open.Enqueue(next);
            }
        }
    }

    /// <summary>Pressure resting on the surface of a body of liquid.</summary>
    private float PressureAbove(TilePosition surface)
    {
        if (surface.Y == 0)
        {
            return _pressureAtTop;
        }

        return GasPressure(_world[surface]) ?? GasPressure(_world[surface with { Y = surface.Y - 1 }]) ?? 0;
    }

    private bool TryMeasure(TilePosition position, out LiquidColumn column)
    {
        var tile = _world[position];
        var materials = _world.Materials;
        var mass = 0f;
        for (var i = 0; i < tile.Count; i++)
        {
            if (materials[tile[i].MaterialIndex].Phase == MaterialPhase.Liquid)
            {
                mass += tile[i].Mass;
            }
        }

        if (mass <= 0)
        {
            column = default;
            return false;
        }

        // In a mixed tile the liquid sits between the grains, so it stands higher than its volume alone.
        var volume = tile.FractionOf(MaterialPhase.Liquid, materials);
        var space = 1 - tile.FractionOf(MaterialPhase.Solid, materials);
        column = new LiquidColumn(mass / volume, MathF.Min(1, volume / space));
        return true;
    }

    /// <summary>Pressure, in kilopascals, from the weight of a depth of liquid in meters.</summary>
    public static float Weight(float density, float depth) => density * Gravity * depth / PascalsPerKilopascal;

    private int IndexOf(TilePosition position) => position.Y * _world.Width + position.X;

    private readonly record struct LiquidColumn(float Density, float Height);
}
