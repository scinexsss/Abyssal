using System;
using System.Linq;
using Abyssal.Gameplay.Base;
using Abyssal.Gameplay.Crew;
using Abyssal.Gameplay.Plants;
using Abyssal.Gameplay.Wildlife;
using Abyssal.Simulation.World;

namespace Abyssal.Gameplay.Player;

/// <summary>
/// The condition and belongings of the player's character. Breath and health change at the same rates
/// as a crew member's, which are in crew.json.
/// </summary>
public sealed class PlayerState
{
    // Breathing changes tiles, so it is done in whole seconds instead of every step.
    private const double SecondsPerBreath = 1;

    private readonly PlayerSettings _settings;
    private readonly NeedDefinition _oxygenNeed;
    private readonly double _healthRecovery;
    private readonly ResearchBase _base;
    private readonly Breathing _breathing;
    private readonly DivingSuit _suit;
    private double _secondsUntilBreath = SecondsPerBreath;

    public PlayerState(
        PlayerSettings settings, CrewDefinitions crew, Breathing breathing, ResearchBase researchBase)
    {
        _settings = settings;
        _oxygenNeed = crew.Needs.Single(need => need.Id == "oxygen");
        _healthRecovery = crew.Settings.HealthRecoveryPerSecond;
        _base = researchBase;
        _breathing = breathing;
        _suit = new DivingSuit(settings.SuitOxygenKilograms);
    }

    /// <summary>Raised when health runs out. The character has already recovered by then.</summary>
    public event Action? Collapsed;

    /// <summary>From 0 to <see cref="CrewMember.FullLevel"/>.</summary>
    public double Health { get; private set; } = CrewMember.FullLevel;

    /// <summary>From 0 to <see cref="CrewMember.FullLevel"/>. Health falls once it runs out.</summary>
    public double Breath { get; private set; } = CrewMember.FullLevel;

    public bool WearsSuit => _suit.IsWorn;

    public double SuitOxygenKilograms => _suit.OxygenKilograms;

    public double SuitOxygenShare => _suit.OxygenShare;

    public double OrganicMaterialKilograms { get; private set; }

    public bool HasRoomFor(double organicMaterial) =>
        OrganicMaterialKilograms + organicMaterial <= _settings.OrganicMaterialKilograms;

    public void PutOnSuit() => _suit.PutOn();

    /// <summary>Hangs the suit up, where its tank is refilled from the base's air.</summary>
    public void TakeOffSuit() => _suit.TakeOff(_base.Air);

    /// <summary>Refills the suit's tank outside the base, as far as the base has power for it.</summary>
    public void RefillSuit(SuitRefillDefinition station, double seconds) => _suit.Refill(station, _base.Power, seconds);

    /// <summary>Cuts a grown plant, if there is room to carry what it gives.</summary>
    public void Harvest(Plant plant)
    {
        if (HasRoomFor(plant.HarvestKilograms))
        {
            OrganicMaterialKilograms += plant.Harvest();
        }
    }

    /// <summary>Catches a fish, if there is room to carry it.</summary>
    public void Catch(Fish fish, OceanLife oceanLife)
    {
        if (HasRoomFor(fish.Species.Kilograms) && oceanLife.Remove(fish))
        {
            OrganicMaterialKilograms += fish.Species.Kilograms;
        }
    }

    /// <summary>Puts as much of the carried organic material in a reactor as fits.</summary>
    public void Refuel(Reactor reactor) => OrganicMaterialKilograms -= reactor.AddFuel(OrganicMaterialKilograms);

    /// <summary>Advances the character's condition by one fixed simulation step.</summary>
    public void Advance(TilePosition position, double seconds)
    {
        _secondsUntilBreath -= seconds;
        if (_secondsUntilBreath > 0)
        {
            return;
        }

        _secondsUntilBreath += SecondsPerBreath;
        var breath = _breathing.Take(position, _suit, _settings.BreathKilogramsPerSecond * SecondsPerBreath);
        var change = breath > 0 ? _oxygenNeed.RefillPerSecond : -_oxygenNeed.DepletionPerSecond;
        Breath = Math.Clamp(Breath + change * SecondsPerBreath, 0, CrewMember.FullLevel);

        var healthChange = Breath > 0 ? _healthRecovery : -_oxygenNeed.DamagePerSecondWhenEmpty;
        Health = Math.Min(CrewMember.FullLevel, Health + healthChange * SecondsPerBreath);
        if (Health <= 0)
        {
            Health = CrewMember.FullLevel;
            Breath = CrewMember.FullLevel;
            TakeOffSuit();
            Collapsed?.Invoke();
        }
    }
}
