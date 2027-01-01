using System;

namespace Abyssal.Gameplay.Base;

/// <summary>One person's diving suit and the oxygen in its tank, which starts full.</summary>
public sealed class DivingSuit
{
    private const double FullTolerance = 1e-6;

    private readonly double _tankKilograms;

    public DivingSuit(double tankKilograms)
    {
        _tankKilograms = tankKilograms;
        OxygenKilograms = tankKilograms;
    }

    public bool IsWorn { get; private set; }

    public double OxygenKilograms { get; private set; }

    public double OxygenShare => OxygenKilograms / _tankKilograms;

    public bool IsFull => OxygenKilograms >= _tankKilograms - FullTolerance;

    public void PutOn() => IsWorn = true;

    /// <summary>Hangs the suit up, where its tank is refilled from the base's air.</summary>
    public void TakeOff(BaseAir air)
    {
        IsWorn = false;
        OxygenKilograms += air.TakeOxygen(_tankKilograms - OxygenKilograms);
    }

    /// <summary>Refills the tank outside the base, as far as the base has power for it.</summary>
    public void Refill(SuitRefillDefinition station, PowerGrid power, double seconds)
    {
        var wanted = Math.Min(station.KilogramsPerSecond * seconds, _tankKilograms - OxygenKilograms);
        OxygenKilograms += power.Draw(wanted * station.KilojoulesPerKilogram) / station.KilojoulesPerKilogram;
    }

    /// <summary>Takes up to the given oxygen out of the tank and returns how much there was.</summary>
    internal double TakeOxygen(double kilograms)
    {
        var taken = Math.Min(kilograms, OxygenKilograms);
        OxygenKilograms -= taken;
        return taken;
    }
}
