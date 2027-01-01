using System.Collections.Generic;
using System.IO;
using System.Linq;
using Abyssal.Gameplay.Base;
using Abyssal.Gameplay.Player;
using Abyssal.Gameplay.Wildlife;
using Abyssal.Simulation.Data;
using Abyssal.Simulation.World;

namespace Abyssal.Gameplay.Crew;

/// <summary>Who lives in the base when a game starts, and when they look after it. The shipped values are in base_crew.json.</summary>
public sealed record BaseCrewPlan
{
    public required IReadOnlyList<Member> Members { get; init; }
    public required ChoreSettings Chores { get; init; }

    public static BaseCrewPlan Load() =>
        DataFile.Parse<BaseCrewPlan>(DataFile.ReadEmbedded(typeof(BaseCrewPlan).Assembly, "base_crew.json"));

    public sealed record Member
    {
        public required string Name { get; init; }

        /// <summary>The skill they start with.</summary>
        public required string Skill { get; init; }

        /// <summary>How full their needs start, so that the crew do not all sleep and eat at once.</summary>
        public required IReadOnlyDictionary<string, double> Needs { get; init; }
    }
}

/// <summary>The crew who live in a base and keep it running.</summary>
public sealed class BaseCrew
{
    private readonly BaseCrewWorld _world;
    private readonly CrewChores _chores;
    private readonly LockOperator _lock;

    /// <param name="plan">Who the crew are. Each of them needs a bed.</param>
    /// <param name="definitions">Crew balancing data.</param>
    /// <param name="settings">How much a person breathes and what a suit holds.</param>
    /// <param name="world">The world the base stands in.</param>
    /// <param name="researchBase">Where they live.</param>
    /// <param name="oceanLife">The wild plants they can gather.</param>
    /// <param name="breathing">Where people get their oxygen.</param>
    /// <param name="lockOperator">Shares the water lock with the player.</param>
    public BaseCrew(
        BaseCrewPlan plan,
        CrewDefinitions definitions,
        PlayerSettings settings,
        TileWorld world,
        ResearchBase researchBase,
        OceanLife oceanLife,
        Breathing breathing,
        LockOperator lockOperator)
    {
        _lock = lockOperator;
        _world = new BaseCrewWorld(definitions, settings, world, researchBase, breathing, lockOperator);
        System = new CrewSystem(definitions, _world);
        var beds = researchBase.Fixtures.Where(fixture => fixture.Definition.CrewSupply is { IsPersonal: true }).ToArray();
        if (beds.Length < plan.Members.Count)
        {
            throw new InvalidDataException("The base has fewer beds than crew members.");
        }

        for (var i = 0; i < plan.Members.Count; i++)
        {
            AddMember(plan.Members[i], BaseCrewWorld.PlaceAt(beds[i]), settings.SuitOxygenKilograms);
        }

        _chores = new CrewChores(plan.Chores, System, _world, researchBase, oceanLife);
    }

    public CrewSystem System { get; }

    /// <summary>Advances the crew by one fixed simulation step.</summary>
    public void Advance(double seconds)
    {
        _lock.Advance(seconds);
        _world.Advance(System.Members, seconds);
        _chores.Advance(seconds);
        System.Advance(seconds);
    }

    private void AddMember(BaseCrewPlan.Member plan, TilePosition position, double suitOxygen)
    {
        var member = System.AddMember(plan.Name, position, new DivingSuit(suitOxygen));
        member.Unlock(plan.Skill);
        foreach (var (need, level) in plan.Needs)
        {
            member.SetNeedLevel(need, level);
        }

        _lock.Watch(member);
    }
}
