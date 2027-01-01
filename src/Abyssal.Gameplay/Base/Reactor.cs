using System;

namespace Abyssal.Gameplay.Base;

/// <summary>Burns organic material to charge the batteries, and only as much as they have room for.</summary>
public sealed class Reactor
{
    private readonly ReactorDefinition _definition;
    private readonly Upkeep? _upkeep;
    private bool _isRunning;

    internal Reactor(ReactorDefinition definition, Upkeep? upkeep)
    {
        _definition = definition;
        _upkeep = upkeep;
        FuelKilograms = definition.StartingFuelKilograms;
    }

    public double FuelKilograms { get; private set; }

    public double FuelCapacityKilograms => _definition.FuelCapacityKilograms;

    internal MachineState State =>
        FuelKilograms <= 0 ? MachineState.Off : _isRunning ? MachineState.Operating : MachineState.Idle;

    /// <summary>Adds as much fuel as fits, and returns how much that was.</summary>
    public double AddFuel(double kilograms)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(kilograms);
        var added = Math.Min(kilograms, _definition.FuelCapacityKilograms - FuelKilograms);
        FuelKilograms += added;
        return added;
    }

    internal void Advance(PowerGrid grid, double seconds)
    {
        _isRunning = false;
        if (_upkeep is { IsBroken: true })
        {
            return;
        }

        var most = Math.Min(_definition.Kilowatts * seconds, FuelKilograms * _definition.KilojoulesPerKilogram);
        var stored = grid.Store(most);
        if (stored > 0)
        {
            _isRunning = true;
            FuelKilograms = Math.Max(0, FuelKilograms - stored / _definition.KilojoulesPerKilogram);

            // Running at part power wears it less.
            _upkeep?.Wear(stored / _definition.Kilowatts);
        }
    }
}
