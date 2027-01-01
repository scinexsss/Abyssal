using System;
using System.Collections.Generic;
using System.Linq;
using Abyssal.Gameplay.Base;

namespace Abyssal.Gameplay.Crew;

/// <summary>When the crew look after the base, and how long it takes them.</summary>
public sealed record ChoreSettings
{
    /// <summary>Machines in worse condition than this, from 0 to 1, get maintained.</summary>
    public required double MaintainBelow { get; init; }

    /// <summary>Pots are harvested while the reactor holds less than this share of its fuel.</summary>
    public required double RefuelBelow { get; init; }

    public required double HarvestSeconds { get; init; }
    public required double RefuelSeconds { get; init; }
}

/// <summary>
/// Turns what the base needs into tasks for the crew, and applies the result of each one. A task is
/// cancelled when it is no longer needed, for example because the player has done it.
/// </summary>
internal sealed class CrewChores
{
    private const string Repair = "repair";
    private const string Haul = "haul";
    private const double SecondsBetweenChecks = 1;

    // Maintenance by the player can stop just short of perfect, which is not worth a visit.
    private const double GoodCondition = 0.95;

    private readonly ChoreSettings _settings;
    private readonly CrewSystem _crew;
    private readonly Fixture[] _machines;
    private readonly Fixture[] _pots;
    private readonly Fixture? _reactor;

    // What each open task is about: a fixture, or the member who carries something.
    private readonly Dictionary<object, Chore> _open = [];
    private double _secondsUntilCheck;

    public CrewChores(ChoreSettings settings, CrewSystem crew, ResearchBase researchBase)
    {
        _settings = settings;
        _crew = crew;
        _machines = researchBase.Fixtures.Where(fixture => fixture.Upkeep is not null).ToArray();
        _pots = researchBase.Fixtures.Where(fixture => fixture.PlantPot is not null).ToArray();
        _reactor = researchBase.Fixtures.FirstOrDefault(fixture => fixture.Reactor is not null);
        crew.TaskCompleted += Finish;
    }

    public void Advance(double seconds)
    {
        _secondsUntilCheck -= seconds;
        if (_secondsUntilCheck > 0)
        {
            return;
        }

        _secondsUntilCheck += Math.Max(seconds, SecondsBetweenChecks);
        foreach (var (subject, chore) in _open.Where(open => !open.Value.IsNeeded()).ToArray())
        {
            _open.Remove(subject);
            _crew.CancelTask(chore.Task);
        }

        PlanMaintenance();
        if (_reactor?.Reactor is { } reactor)
        {
            PlanRefueling(_reactor, reactor);
            PlanHarvest(reactor);
        }
    }

    private void PlanMaintenance()
    {
        foreach (var machine in _machines)
        {
            var upkeep = machine.Upkeep!;
            if (upkeep.Condition < _settings.MaintainBelow && !_open.ContainsKey(machine))
            {
                _open[machine] = new Chore(
                    _crew.AddTask(Repair, BaseCrewWorld.PlaceAt(machine), upkeep.SecondsToRestore),
                    IsNeeded: () => upkeep.Condition < GoodCondition,
                    Apply: _ => upkeep.Maintain(upkeep.SecondsToRestore));
            }
        }
    }

    private void PlanRefueling(Fixture fixture, Reactor reactor)
    {
        foreach (var member in _crew.Members)
        {
            if (IsCarrying(member) && HasRoom(reactor) && !_open.ContainsKey(member))
            {
                _open[member] = new Chore(
                    _crew.AddTask(Haul, BaseCrewWorld.PlaceAt(fixture), _settings.RefuelSeconds, onlyFor: member),
                    IsNeeded: () => IsCarrying(member) && HasRoom(reactor),
                    Apply: worker => worker.OrganicMaterialKilograms -= reactor.AddFuel(worker.OrganicMaterialKilograms));
            }
        }
    }

    private void PlanHarvest(Reactor reactor)
    {
        // Counts what is already on its way, so that no more is cut than the reactor has use for.
        var expected = reactor.FuelKilograms
            + _crew.Members.Sum(member => member.OrganicMaterialKilograms)
            + _pots.Where(_open.ContainsKey).Sum(pot => pot.PlantPot!.HarvestKilograms);
        foreach (var fixture in _pots)
        {
            var pot = fixture.PlantPot!;
            if (expected >= _settings.RefuelBelow * reactor.FuelCapacityKilograms)
            {
                return;
            }

            if (pot.IsGrown && !_open.ContainsKey(fixture))
            {
                expected += pot.HarvestKilograms;
                _open[fixture] = new Chore(
                    _crew.AddTask(Haul, BaseCrewWorld.PlaceAt(fixture), _settings.HarvestSeconds),
                    IsNeeded: () => pot.IsGrown,
                    Apply: worker => worker.OrganicMaterialKilograms += pot.Harvest());
            }
        }
    }

    private static bool IsCarrying(CrewMember member) => member is { IsAlive: true, OrganicMaterialKilograms: > 0 };

    private static bool HasRoom(Reactor reactor) => reactor.FuelKilograms < reactor.FuelCapacityKilograms;

    private void Finish(CrewTask task, CrewMember worker)
    {
        var subject = _open.FirstOrDefault(open => open.Value.Task == task).Key;
        if (subject is not null && _open.Remove(subject, out var chore))
        {
            chore.Apply(worker);
        }
    }

    private sealed record Chore(CrewTask Task, Func<bool> IsNeeded, Action<CrewMember> Apply);
}
