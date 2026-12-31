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

        Assert.Equal(["oxygen", "water", "food"], definitions.Needs.Select(need => need.Id));
        Assert.NotEmpty(definitions.SkillTrees);
    }

    [Theory]
    [InlineData("\"requires\": [\"digging\"]", "\"requires\": [\"masterBuilder\"]")]
    [InlineData("{ \"haul\": 0.25 }", "{ \"juggle\": 0.25 }")]
    [InlineData("\"id\": \"water\"", "\"id\": \"oxygen\"")]
    [InlineData("\"stressBreakEndsAt\": 50.0", "\"stressBreakEndsAt\": 100.0")]
    [InlineData("\"decisionIntervalSeconds\": 1.0", "\"decisionIntervalSeconds\": 0")]
    public void RejectsInconsistentData(string original, string replacement)
    {
        Assert.Contains(original, Shipped);

        Assert.Throws<InvalidDataException>(() => CrewDefinitions.Parse(Shipped.Replace(original, replacement)));
    }

    [Fact]
    public void RejectsMissingValues()
    {
        var incomplete = Shipped.Replace("\"moveTilesPerSecond\": 2.0,", "");

        Assert.Throws<JsonException>(() => CrewDefinitions.Parse(incomplete));
    }
}
