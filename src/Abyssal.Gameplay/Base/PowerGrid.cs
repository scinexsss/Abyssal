using System;
using System.Collections.Generic;
using System.Linq;

namespace Abyssal.Gameplay.Base;

/// <summary>Stores energy for the base. A broken battery keeps its charge but cannot be used.</summary>
public sealed class Battery
{
    private readonly BatteryDefinition _definition;
    private readonly Upkeep? _upkeep;

    internal Battery(BatteryDefinition definition, Upkeep? upkeep)
    {
        _definition = definition;
        _upkeep = upkeep;
        Kilojoules = definition.StartingKilojoules;
    }

    public double Kilojoules { get; private set; }

    public double Capacity => _definition.CapacityKilojoules;

    internal MachineState State => Kilojoules > 0 ? MachineState.Operating : MachineState.Off;

    internal bool IsUsable => _upkeep is not { IsBroken: true };

    /// <summary>Adds energy, or takes it when negative, within what the battery can hold.</summary>
    internal double Change(double kilojoules)
    {
        var before = Kilojoules;
        Kilojoules = Math.Clamp(before + kilojoules, 0, Capacity);
        return Kilojoules - before;
    }

    internal void Wear(double seconds) => _upkeep?.Wear(seconds);
}

/// <summary>
/// The base's electricity. Reactors charge the batteries and machines draw from them, so a base
/// without a working battery has no power.
/// </summary>
public sealed class PowerGrid
{
    private readonly Battery[] _batteries;

    internal PowerGrid(IEnumerable<Battery> batteries) => _batteries = batteries.ToArray();

    /// <summary>Energy that machines can draw now.</summary>
    public double Kilojoules => _batteries.Where(battery => battery.IsUsable).Sum(battery => battery.Kilojoules);

    /// <summary>What every battery could hold together, broken ones included.</summary>
    public double Capacity => _batteries.Sum(battery => battery.Capacity);

    /// <summary>Takes up to the given energy and returns how much there was.</summary>
    internal double Draw(double kilojoules) => -Change(-kilojoules);

    /// <summary>Stores up to the given energy and returns how much fitted.</summary>
    internal double Store(double kilojoules) => Change(kilojoules);

    internal void Advance(double seconds)
    {
        foreach (var battery in _batteries)
        {
            battery.Wear(seconds);
        }
    }

    private double Change(double kilojoules)
    {
        var changed = 0.0;
        foreach (var battery in _batteries)
        {
            if (battery.IsUsable)
            {
                changed += battery.Change(kilojoules - changed);
            }
        }

        return changed;
    }
}
