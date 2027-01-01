using System;

namespace Abyssal.Gameplay.Base;

/// <summary>The condition of a machine. It wears down in use, and the machine stops when none is left.</summary>
public sealed class Upkeep
{
    private readonly UpkeepDefinition _definition;

    internal Upkeep(UpkeepDefinition definition) => _definition = definition;

    /// <summary>From 0, broken, to 1, as new.</summary>
    public double Condition { get; private set; } = 1;

    public bool IsBroken => Condition <= 0;

    /// <summary>Restores the condition by some seconds of maintenance.</summary>
    public void Maintain(double seconds) => Condition = Math.Min(1, Condition + seconds / _definition.SecondsToRestore);

    /// <summary>How long it takes to restore it from its present condition.</summary>
    public double SecondsToRestore => (1 - Condition) * _definition.SecondsToRestore;

    internal void Wear(double seconds) => Condition = Math.Max(0, Condition - seconds / _definition.SecondsToWearOut);
}
