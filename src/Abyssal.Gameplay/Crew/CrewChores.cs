using System;
using System.Collections.Generic;
using System.Linq;
using Abyssal.Gameplay.Base;
using Abyssal.Gameplay.Plants;
using Abyssal.Gameplay.Wildlife;
using Abyssal.Simulation.World;

namespace Abyssal.Gameplay.Crew;

/// <summary>When the crew look after the base, and how long it takes them.</summary>
public sealed record ChoreSettings
{
    /// <summary>Machines in worse condition than this, from 0 to 1, get maintained.</summary>
    public required double MaintainBelow { get; init; }

    /// <summary>Plants are harvested while the reactor holds less than this share of its fuel.</summary>
    public required double RefuelBelow { get; init; }

    /// <summary>How far from the water lock, in tiles, they go for wild plants. Further out, their oxygen gets short.</summary>
    public required int GatherWithin { get; init; }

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
    private const string Explore = "explore";
    private const double SecondsBetweenChecks = 1;

    // Maintenance by the player can stop just short of perfect, which is not worth a visit.
    private const double GoodCondition = 0.95;

    private readonly ChoreSettings _settings;
    private readonly CrewSystem _crew;
    private readonly ICrewWorld _world;
    private readonly ResearchBase _base;
    private readonly OceanLife _oceanLife;
    private readonly Fixture[] _machines;
    private readonly Fixture[] _pots;
    private readonly Fixture? _reactor;

    // What each open task is about: a machine, a plant, or the member who carries something.
    private readonly Dictionary<object, Chore> _open = [];
    private double _secondsUntilCheck;

    public CrewChores(
        ChoreSettings settings, CrewSystem crew, ICrewWorld world, ResearchBase researchBase, OceanLife oceanLife)
    {
        _settings = settings;
        _crew = crew;
        _world = world;
        _base = researchBase;
        _oceanLife = oceanLife;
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
            PlanHarvest(reactor);
            PlanRefueling(_reactor, reactor);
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
                    _crew.AddTask(
                        Repair, BaseCrewWorld.PlaceAt(machine), upkeep.SecondsToRestore,
                        description: $"Maintaining the {NameOf(machine)}"),
                    IsNeeded: () => upkeep.Condition < GoodCondition,
                    Apply: _ => upkeep.Maintain(upkeep.SecondsToRestore));
            }
        }
    }

    private void PlanRefueling(Fixture fixture, Reactor reactor)
    {
        foreach (var member in _crew.Members)
        {
            if (IsCarrying(member) && HasRoom(reactor) && !_open.ContainsKey(member) && !CanHarvestMore(member))
            {
                _open[member] = new Chore(
                    _crew.AddTask(
                        Haul, BaseCrewWorld.PlaceAt(fixture), _settings.RefuelSeconds,
                        onlyFor: member, description: $"Fueling the {NameOf(fixture)}"),
                    IsNeeded: () => IsCarrying(member) && HasRoom(reactor),
                    Apply: worker => worker.OrganicMaterialKilograms -= reactor.AddFuel(worker.OrganicMaterialKilograms));
            }
        }
    }

    /// <summary>Plans to cut pots first, and wild plants when that is not enough.</summary>
    private void PlanHarvest(Reactor reactor)
    {
        // Counts what is already on its way, so that no more is cut than the reactor has use for.
        var missing = _settings.RefuelBelow * reactor.FuelCapacityKilograms
            - reactor.FuelKilograms
            - _crew.Members.Where(member => member.IsAlive).Sum(member => member.OrganicMaterialKilograms)
            - _open.Keys.OfType<Plant>().Sum(plant => plant.HarvestKilograms);
        if (missing <= 0)
        {
            return;
        }

        foreach (var pot in _pots)
        {
            Plan(pot.PlantPot!, Haul, BaseCrewWorld.PlaceAt(pot), $"Harvesting the {NameOf(pot)}", () => true);
        }

        var lockExit = _base.WaterLock.OuterHatch;
        var wildPlants = _oceanLife.Plants
            .Select(wild => (Wild: wild, Distance: Math.Max(
                Math.Abs(wild.Tile.X - lockExit.X), Math.Abs(wild.Tile.Y - lockExit.Y))))
            .Where(plant => plant.Distance <= _settings.GatherWithin)
            .OrderBy(plant => plant.Distance);
        foreach (var (wild, _) in wildPlants)
        {
            Plan(
                wild.Plant, Explore, wild.Tile, $"Gathering {wild.Species.Name.ToLowerInvariant()}",
                () => _oceanLife.Plants.Contains(wild));
        }

        void Plan(Plant plant, string taskType, TilePosition place, string description, Func<bool> exists)
        {
            if (missing <= 0 || !plant.IsGrown || _open.ContainsKey(plant))
            {
                return;
            }

            var task = _crew.AddTask(taskType, place, _settings.HarvestSeconds, description: description);
            var chore = new Chore(
                task,
                IsNeeded: () => plant.IsGrown && exists() && _crew.Members.Any(member => CanDo(member, task)),
                Apply: worker => worker.OrganicMaterialKilograms += plant.Harvest());
            if (chore.IsNeeded())
            {
                _open[plant] = chore;
                missing -= plant.HarvestKilograms;
            }
            else
            {
                _crew.CancelTask(task);
            }
        }
    }

    /// <summary>Whether there is another plant that someone could cut before they go to the reactor.</summary>
    private bool CanHarvestMore(CrewMember member) => _open.Any(open =>
        open.Key is Plant && open.Value.Task.Worker is null && CanDo(member, open.Value.Task));

    private bool CanDo(CrewMember member, CrewTask task) =>
        member.IsAlive && member.IsQualifiedFor(task) && _world.PathLength(member, task.Position) is not null;

    private static string NameOf(Fixture fixture) => fixture.Definition.Name.ToLowerInvariant();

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
