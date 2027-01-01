using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json.Serialization;
using Abyssal.Simulation.Data;

namespace Abyssal.Gameplay.Crew;

public enum NeedSource
{
    /// <summary>Taken continuously from wherever the crew member is, such as oxygen.</summary>
    Surroundings,

    /// <summary>Taken only by going to a supply, such as food.</summary>
    Supplies,
}

public sealed record CrewSettings
{
    public required double DecisionIntervalSeconds { get; init; }
    public required double WalkTilesPerSecond { get; init; }
    public required double SeabedTilesPerSecond { get; init; }
    public required double DistancePenaltyPerTile { get; init; }
    public required double ExperiencePerWorkSecond { get; init; }
    public required double ExperiencePerSkillPoint { get; init; }
    public required int StartingSkillPoints { get; init; }

    /// <summary>The most points one member can ever have, which is what makes their choices matter.</summary>
    public required int MaxSkillPoints { get; init; }
    public required double HealthRecoveryPerSecond { get; init; }
    public required double StressRecoveryPerSecond { get; init; }
    public required double StressBreakStartsAt { get; init; }
    public required double StressBreakEndsAt { get; init; }
    public required double WorkSpeedLostAtFullStress { get; init; }

    /// <summary>The need that members refill whenever they have nothing else to do.</summary>
    public required string LeisureNeed { get; init; }
}

public sealed record NeedDefinition
{
    public required string Id { get; init; }
    public required string Name { get; init; }

    /// <summary>What someone who refills it is doing, as shown to the player.</summary>
    public required string Activity { get; init; }

    public required NeedSource Source { get; init; }
    public required double DepletionPerSecond { get; init; }
    public required double RefillPerSecond { get; init; }
    public required double SeekBelow { get; init; }
    public required double StressfulBelow { get; init; }
    public required double StressPerSecond { get; init; }
    public required double DamagePerSecondWhenEmpty { get; init; }
}

/// <summary>Something a skill lets a crew member use, such as a tool, a suit or a station.</summary>
public sealed record AbilityDefinition
{
    public required string Id { get; init; }
    public required string Name { get; init; }
}

public sealed record TaskTypeDefinition
{
    public required string Id { get; init; }
    public required string Name { get; init; }

    /// <summary>The ability needed for any task of this type, or null when anyone can do it.</summary>
    public string? RequiredAbility { get; init; }
}

public sealed record SkillTreeDefinition
{
    public required string Id { get; init; }
    public required string Name { get; init; }
}

public sealed record SkillDefinition
{
    private static readonly IReadOnlyDictionary<string, double> NoBonuses = new Dictionary<string, double>();

    public required string Id { get; init; }
    public required string Name { get; init; }

    /// <summary>The trees this skill belongs to. A hybrid skill belongs to more than one.</summary>
    public required IReadOnlyList<string> Trees { get; init; }
    public required int Cost { get; init; }

    /// <summary>Skills needed first. A skill that needs none is a starting point.</summary>
    public required IReadOnlyList<string> Requires { get; init; }
    public IReadOnlyList<string> Abilities { get; init; } = [];
    public IReadOnlyDictionary<string, double> WorkSpeedBonuses { get; init; } = NoBonuses;

    /// <summary>Extra work speed that only counts for tasks in water.</summary>
    public IReadOnlyDictionary<string, double> UnderwaterWorkSpeedBonuses { get; init; } = NoBonuses;
    public IReadOnlyDictionary<string, double> NeedCapacityBonuses { get; init; } = NoBonuses;
    public double SeabedSpeedBonus { get; init; }

    [JsonIgnore]
    public bool IsHybrid => Trees.Count > 1;
}

/// <summary>All crew balancing data. The shipped values are in crew.json.</summary>
public sealed record CrewDefinitions
{
    public required CrewSettings Settings { get; init; }
    public required IReadOnlyList<NeedDefinition> Needs { get; init; }
    public required IReadOnlyList<AbilityDefinition> Abilities { get; init; }
    public required IReadOnlyList<TaskTypeDefinition> TaskTypes { get; init; }
    public required IReadOnlyList<SkillTreeDefinition> SkillTrees { get; init; }
    public required IReadOnlyList<SkillDefinition> Skills { get; init; }

    public static CrewDefinitions LoadDefault() =>
        Parse(DataFile.ReadEmbedded(typeof(CrewDefinitions).Assembly, "crew.json"));

    public static CrewDefinitions Parse(string json)
    {
        var definitions = DataFile.Parse<CrewDefinitions>(json);
        definitions.Validate();
        return definitions;
    }

    private void Validate()
    {
        Require(Settings.DecisionIntervalSeconds > 0, "decisionIntervalSeconds must be above 0.");
        Require(Settings.WalkTilesPerSecond > 0, "walkTilesPerSecond must be above 0.");
        Require(Settings.SeabedTilesPerSecond > 0, "seabedTilesPerSecond must be above 0.");
        Require(
            Settings.StartingSkillPoints >= 0 && Settings.StartingSkillPoints <= Settings.MaxSkillPoints,
            "startingSkillPoints must be between 0 and maxSkillPoints.");
        Require(Settings.DistancePenaltyPerTile >= 0, "distancePenaltyPerTile must not be negative.");
        Require(Settings.ExperiencePerWorkSecond >= 0, "experiencePerWorkSecond must not be negative.");
        Require(Settings.ExperiencePerSkillPoint > 0, "experiencePerSkillPoint must be above 0.");
        Require(Settings.HealthRecoveryPerSecond >= 0, "healthRecoveryPerSecond must not be negative.");
        Require(Settings.StressRecoveryPerSecond >= 0, "stressRecoveryPerSecond must not be negative.");
        Require(
            Settings.StressBreakEndsAt >= 0
                && Settings.StressBreakEndsAt < Settings.StressBreakStartsAt
                && Settings.StressBreakStartsAt <= CrewMember.FullLevel,
            "A stress break must end at a lower stress than it starts, within 0 to 100.");
        Require(
            Settings.WorkSpeedLostAtFullStress is >= 0 and < 1,
            "workSpeedLostAtFullStress must be at least 0 and below 1.");

        RequireUniqueIds("need", Needs.Select(need => need.Id));
        Require(
            Needs.Any(need => need.Id == Settings.LeisureNeed && need.Source == NeedSource.Supplies),
            "leisureNeed must be a need that is refilled from supplies.");
        foreach (var need in Needs)
        {
            Require(
                need.DepletionPerSecond > 0 && need.RefillPerSecond > need.DepletionPerSecond,
                $"Need '{need.Id}' must deplete, and refill faster than it depletes.");
            Require(
                need.SeekBelow is > 0 and < CrewMember.FullLevel
                    && need.StressfulBelow is >= 0 and <= CrewMember.FullLevel,
                $"Need '{need.Id}' has a threshold outside 0 to 100.");
            Require(
                need.StressPerSecond >= 0 && need.DamagePerSecondWhenEmpty >= 0,
                $"Need '{need.Id}' has a negative stress or damage rate.");
        }

        RequireUniqueIds("ability", Abilities.Select(ability => ability.Id));
        RequireUniqueIds("task type", TaskTypes.Select(type => type.Id));
        RequireUniqueIds("skill tree", SkillTrees.Select(tree => tree.Id));
        RequireUniqueIds("skill", Skills.Select(skill => skill.Id));
        foreach (var type in TaskTypes)
        {
            Require(
                type.RequiredAbility is null || Skills.Any(skill => skill.Abilities.Contains(type.RequiredAbility)),
                $"Task type '{type.Id}' requires '{type.RequiredAbility}', which no skill gives.");
        }

        ValidateSkills();
    }

    private void ValidateSkills()
    {
        var needIds = Needs.Select(need => need.Id).ToHashSet();
        var abilityIds = Abilities.Select(ability => ability.Id).ToHashSet();
        var taskTypeIds = TaskTypes.Select(type => type.Id).ToHashSet();
        var treeIds = SkillTrees.Select(tree => tree.Id).ToHashSet();

        // Requiring prerequisites to be listed first also rules out cycles, which could never be unlocked.
        var listed = new Dictionary<string, SkillDefinition>();
        foreach (var skill in Skills)
        {
            Require(skill.Cost > 0, $"Skill '{skill.Id}' must cost at least 1 point.");
            Require(skill.SeabedSpeedBonus >= 0, $"Skill '{skill.Id}' has a negative seabed speed bonus.");
            Require(
                skill.Trees.Count > 0 && skill.Trees.All(treeIds.Contains),
                $"Skill '{skill.Id}' must belong to known skill trees.");
            Require(
                skill.Abilities.All(abilityIds.Contains), $"Skill '{skill.Id}' gives an unknown ability.");
            Require(
                skill.Requires.All(listed.ContainsKey),
                $"Skill '{skill.Id}' requires a skill that is not listed before it.");
            Require(
                !skill.IsHybrid
                    || skill.Trees.All(tree => skill.Requires.Any(required => listed[required].Trees.Contains(tree))),
                $"Hybrid skill '{skill.Id}' must require a skill from each of its trees.");
            RequireBonuses(skill, skill.WorkSpeedBonuses, taskTypeIds);
            RequireBonuses(skill, skill.UnderwaterWorkSpeedBonuses, taskTypeIds);
            RequireBonuses(skill, skill.NeedCapacityBonuses, needIds);
            listed.Add(skill.Id, skill);
        }

        foreach (var tree in SkillTrees)
        {
            Require(
                Skills.Any(skill => skill.Requires.Count == 0 && skill.Trees.Contains(tree.Id)),
                $"Skill tree '{tree.Id}' has no starting point.");
        }
    }

    private static void RequireBonuses(
        SkillDefinition skill, IReadOnlyDictionary<string, double> bonuses, HashSet<string> knownIds)
    {
        foreach (var (id, bonus) in bonuses)
        {
            Require(knownIds.Contains(id), $"Skill '{skill.Id}' improves '{id}', which does not exist.");
            Require(bonus > 0, $"Skill '{skill.Id}' must have a positive bonus for '{id}'.");
        }
    }

    private static void RequireUniqueIds(string kind, IEnumerable<string> ids)
    {
        var seen = new HashSet<string>();
        foreach (var id in ids)
        {
            Require(seen.Add(id), $"The {kind} '{id}' is defined twice.");
        }
    }

    private static void Require(bool condition, string message)
    {
        if (!condition)
        {
            throw new InvalidDataException(message);
        }
    }
}
