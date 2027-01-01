using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using Abyssal.Gameplay.Crew;
using Abyssal.Simulation.Data;
using Xunit;

namespace Abyssal.Gameplay.Tests.Crew;

public class CrewDefinitionsTests
{
    private static readonly string Shipped =
        DataFile.ReadEmbedded(typeof(CrewDefinitions).Assembly, "crew.json");

    [Fact]
    public void ShippedDataHasTheNeedsTheDesignAsksFor()
    {
        var definitions = CrewDefinitions.LoadDefault();

        Assert.Equal(["oxygen", "water", "food", "rest", "comfort"], definitions.Needs.Select(need => need.Id));
        Assert.Equal(
            ["engineering", "exploration", "maintenance"], definitions.SkillTrees.Select(tree => tree.Id));
    }

    [Fact]
    public void EveryPairOfTreesHasAnAffordableHybridSkill()
    {
        var definitions = CrewDefinitions.LoadDefault();
        var trees = definitions.SkillTrees.Select(tree => tree.Id).ToArray();

        foreach (var (first, second) in trees.SelectMany((a, i) => trees.Skip(i + 1).Select(b => (a, b))))
        {
            Assert.Contains(definitions.Skills, skill =>
                skill.Trees.Contains(first) && skill.Trees.Contains(second)
                && WithPrerequisites(skill).Sum(needed => needed.Cost) <= definitions.Settings.MaxSkillPoints);
        }

        HashSet<SkillDefinition> WithPrerequisites(SkillDefinition skill) =>
            [skill, .. skill.Requires.SelectMany(id => WithPrerequisites(definitions.Skills.Single(other => other.Id == id)))];
    }

    [Theory]
    [InlineData("\"requires\": [\"excavation\"]", "\"requires\": [\"reinforcedHulls\"]")]
    [InlineData("{ \"explore\": 0.5 }", "{ \"juggle\": 0.5 }")]
    [InlineData("\"id\": \"water\"", "\"id\": \"oxygen\"")]
    [InlineData("\"stressBreakEndsAt\": 50.0", "\"stressBreakEndsAt\": 100.0")]
    [InlineData("[\"structuralWelding\", \"deepLungs\"]", "[\"structuralWelding\"]")]
    [InlineData("\"requiredAbility\": \"welder\"", "\"requiredAbility\": \"wand\"")]
    [InlineData("\"leisureNeed\": \"comfort\"", "\"leisureNeed\": \"oxygen\"")]
    [InlineData("\"decisionIntervalSeconds\": 1.0", "\"decisionIntervalSeconds\": 0")]
    public void RejectsInconsistentData(string original, string replacement)
    {
        Assert.Contains(original, Shipped);

        Assert.Throws<InvalidDataException>(() => CrewDefinitions.Parse(Shipped.Replace(original, replacement)));
    }

    [Fact]
    public void RejectsMissingValues()
    {
        var incomplete = Shipped.Replace("\"walkTilesPerSecond\": 2.0,", "");

        Assert.Throws<JsonException>(() => CrewDefinitions.Parse(incomplete));
    }
}
