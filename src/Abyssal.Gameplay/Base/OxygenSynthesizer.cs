namespace Abyssal.Gameplay.Base;

/// <summary>Uses power to take oxygen out of the sea whenever the base's air has less than it should.</summary>
public sealed class OxygenSynthesizer
{
    private readonly OxygenSynthesizerDefinition _definition;
    private readonly Upkeep? _upkeep;

    internal OxygenSynthesizer(OxygenSynthesizerDefinition definition, Upkeep? upkeep)
    {
        _definition = definition;
        _upkeep = upkeep;
    }

    internal MachineState State { get; private set; } = MachineState.Idle;

    internal void Advance(PowerGrid grid, BaseAir air, double seconds)
    {
        State = grid.Kilojoules > 0 ? MachineState.Idle : MachineState.Off;
        if (_upkeep is { IsBroken: true } || air.OxygenKilograms >= air.FullOxygenKilograms)
        {
            return;
        }

        var needed = _definition.Kilowatts * seconds;
        var share = grid.Draw(needed) / needed;
        if (share > 0)
        {
            State = MachineState.Operating;
            air.AddOxygen(_definition.KilogramsPerSecond * seconds * share);
            _upkeep?.Wear(seconds);
        }
    }
}
