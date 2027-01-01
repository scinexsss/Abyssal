using Abyssal.Gameplay.Plants;

namespace Abyssal.Gameplay.Base;

public enum MachineState
{
    /// <summary>Without the fuel, charge or power it runs on.</summary>
    Off,

    /// <summary>Ready, with nothing to do.</summary>
    Idle,
    Operating,

    /// <summary>Worn out. It does nothing until it is maintained.</summary>
    Broken,
}

/// <summary>
/// One machine or piece of furniture standing in the world. What it can do is the sum of its parts,
/// and a part is null when its definition does not have it.
/// </summary>
public sealed class Fixture
{
    internal Fixture(FixtureDefinition definition, TileArea area)
    {
        Definition = definition;
        Area = area;
        Upkeep = definition.Upkeep is { } upkeep ? new Upkeep(upkeep) : null;
        Reactor = definition.Reactor is { } reactor ? new Reactor(reactor, Upkeep) : null;
        Battery = definition.Battery is { } battery ? new Battery(battery, Upkeep) : null;
        OxygenSynthesizer = definition.OxygenSynthesizer is { } synthesizer
            ? new OxygenSynthesizer(synthesizer, Upkeep)
            : null;
        PlantPot = definition.PlantPot is { } pot ? new Plant(pot) : null;
    }

    public FixtureDefinition Definition { get; }

    public TileArea Area { get; }

    public Upkeep? Upkeep { get; }

    public Reactor? Reactor { get; }

    public Battery? Battery { get; }

    public OxygenSynthesizer? OxygenSynthesizer { get; }

    public Plant? PlantPot { get; }

    /// <summary>What the machine is doing, or null for furniture and plants.</summary>
    public MachineState? State =>
        Upkeep is { IsBroken: true } ? MachineState.Broken
        : Reactor?.State ?? Battery?.State ?? OxygenSynthesizer?.State;
}
