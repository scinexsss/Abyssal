using System.Collections.Generic;
using System.IO;
using System.Linq;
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
    public required double MoveTilesPerSecond { get; init; }
    public required double DistancePenaltyPerTile { get; init; }
    public required double ExperiencePerWorkSecond { get; init; }
    public required double ExperiencePerSkillPoint { get; init; }
    public required double HealthRecoveryPerSecond { get; init; }
    public required double StressRecoveryPerSecond { get; init; }
    public required double StressBreakStartsAt { get; init; }
    public required double StressBreakEndsAt { get; init; }
    public required double WorkSpeedLostAtFullStress { get; init; }
}

public sealed record NeedDefinition
{
    public required string Id { get; init; }
    public required string Name { get; init; }
    public required NeedSource Source { get; init; }
    public required double DepletionPerSecond { get; init; }
    public required double RefillPerSecond { get; init; }
    public required double SeekBelow { get; init; }
    public required double StressfulBelow { get; init; }
    public required double StressPerSecond { get; init; }
    public required double DamagePerSecondWhenEmpty { get; init; }
}

public sealed record TaskTypeDefinition
{
    public required string Id { get; init; }
    public required string Name { get; init; }
}

public sealed record SkillDefinition
{
    public required string Id { get; init; }
    public required string Name { get; init; }
    public required int Cost { get; init; }
    public required IReadOnlyList<string> Requires { get; init; }
    public required IReadOnlyDictionary<string, double> WorkSpeedBonuses { get; init; }
}

public sealed record SkillTreeDefinition
{
    public required string Id { get; init; }
    public required string Name { get; init; }
    public required IReadOnlyList<SkillDefinition> Skills { get; init; }
}

/// <summary>All crew balancing data. The shipped values are in crew.json.</summary>
public sealed record CrewDefinitions
{
    public required CrewSettings Settings { get; init; }
    public required IReadOnlyList<NeedDefinition> Needs { get; init; }
    public required IReadOnlyList<TaskTypeDefinition> TaskTypes { get; init; }
    public required IReadOnlyList<SkillTreeDefinition> SkillTrees { get; init; }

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
        Require(Settings.MoveTilesPerSecond > 0, "moveTilesPerSecond must be above 0.");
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

        RequireUniqueIds("task type", TaskTypes.Select(type => type.Id));
        RequireUniqueIds("skill tree", SkillTrees.Select(tree => tree.Id));
        var taskTypeIds = TaskTypes.Select(type => type.Id).ToHashSet();
        foreach (var tree in SkillTrees)
        {
            ValidateTree(tree, taskTypeIds);
        }
    }

    private static void ValidateTree(SkillTreeDefinition tree, HashSet<string> taskTypeIds)
    {
        // Requiring prerequisites to be listed first also rules out cycles, which could never be unlocked.
        var listed = new HashSet<string>();
        foreach (var skill in tree.Skills)
        {
            Require(skill.Cost > 0, $"Skill '{skill.Id}' must cost at least 1 point.");
            foreach (var required in skill.Requires)
            {
                Require(
                    listed.Contains(required),
                    $"Skill '{skill.Id}' requires '{required}', which must be listed before it in tree '{tree.Id}'.");
            }

            foreach (var (taskType, bonus) in skill.WorkSpeedBonuses)
            {
                Require(taskTypeIds.Contains(taskType), $"Skill '{skill.Id}' improves unknown task type '{taskType}'.");
                Require(bonus > 0, $"Skill '{skill.Id}' must have a positive bonus for '{taskType}'.");
            }

            Require(listed.Add(skill.Id), $"Skill '{skill.Id}' is listed twice in tree '{tree.Id}'.");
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
