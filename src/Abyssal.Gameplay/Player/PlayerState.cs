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
    private readonly TileWorld _world;
    private readonly TileMaterial _oxygen;
    private readonly ResearchBase _base;
    private double _secondsUntilBreath = SecondsPerBreath;

    public PlayerState(
        PlayerSettings settings, CrewDefinitions crew, TileWorld world, TileMaterial oxygen, ResearchBase researchBase)
    {
        _settings = settings;
        _oxygenNeed = crew.Needs.Single(need => need.Id == "oxygen");
        _healthRecovery = crew.Settings.HealthRecoveryPerSecond;
        _world = world;
        _oxygen = oxygen;
        _base = researchBase;
        SuitOxygenKilograms = settings.SuitOxygenKilograms;
    }

    /// <summary>Raised when health runs out. The character has already recovered by then.</summary>
    public event Action? Collapsed;

    /// <summary>From 0 to <see cref="CrewMember.FullLevel"/>.</summary>
    public double Health { get; private set; } = CrewMember.FullLevel;

    /// <summary>From 0 to <see cref="CrewMember.FullLevel"/>. Health falls once it runs out.</summary>
    public double Breath { get; private set; } = CrewMember.FullLevel;

    public bool WearsSuit { get; private set; }

    public double SuitOxygenKilograms { get; private set; }

    public double SuitOxygenShare => SuitOxygenKilograms / _settings.SuitOxygenKilograms;

    public double OrganicMaterialKilograms { get; private set; }

    public bool HasRoomFor(double organicMaterial) =>
        OrganicMaterialKilograms + organicMaterial <= _settings.OrganicMaterialKilograms;

    public void PutOnSuit() => WearsSuit = true;

    /// <summary>Hangs the suit up, where its tank is refilled from the base's air.</summary>
    public void TakeOffSuit()
    {
        WearsSuit = false;
        SuitOxygenKilograms += _base.Air.TakeOxygen(_settings.SuitOxygenKilograms - SuitOxygenKilograms);
    }

    /// <summary>Refills the suit's tank outside the base, as far as the base has power for it.</summary>
    public void RefillSuit(SuitRefillDefinition station, double seconds)
    {
        var wanted = Math.Min(station.KilogramsPerSecond * seconds, _settings.SuitOxygenKilograms - SuitOxygenKilograms);
        SuitOxygenKilograms += _base.Power.Draw(wanted * station.KilojoulesPerKilogram) / station.KilojoulesPerKilogram;
    }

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
        var change = TryBreathe(position) ? _oxygenNeed.RefillPerSecond : -_oxygenNeed.DepletionPerSecond;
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

    private bool TryBreathe(TilePosition position)
    {
        var breath = _settings.BreathKilogramsPerSecond * SecondsPerBreath;
        var tile = _world[position];
        if (tile.IsDry(_world.Materials))
        {
            if (_base.IsInside(position))
            {
                if (_base.Air.OxygenPerTile >= _settings.LeastBreathableKilogramsPerTile)
                {
                    _base.Air.TakeOxygen(breath);
                    return true;
                }
            }
            else if (tile.MassOf(_oxygen) is var oxygen && oxygen >= _settings.LeastBreathableKilogramsPerTile)
            {
                _world[position] = tile.With(_oxygen, (float)(oxygen - breath));
                return true;
            }
        }

        if (WearsSuit && SuitOxygenKilograms > 0)
        {
            SuitOxygenKilograms = Math.Max(0, SuitOxygenKilograms - breath);
            return true;
        }

        return false;
    }
}
