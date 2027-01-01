using System.IO;
using System.Text.Json;
using Abyssal.Simulation.World;
using Xunit;

namespace Abyssal.Simulation.Tests;

public class MaterialCatalogTests
{
    [Fact]
    public void FindsTheSameMaterialByIdAndIndex()
    {
        foreach (var material in GameData.Materials.All)
        {
            Assert.Same(material, GameData.Materials[material.Id]);
            Assert.Same(material, GameData.Materials[material.Index]);
        }
    }

    [Theory]
    [InlineData("""{ "id": "a", "name": "A", "phase": "solid", "color": "#fff", "placedFraction": 1 }""")]
    [InlineData("""{ "id": "a", "name": "A", "phase": "solid", "color": "#fff", "density": 1, "placedFraction": 1.2 }""")]
    [InlineData("""{ "id": "a", "name": "A", "phase": "liquid", "color": "#fff", "density": 1, "placedFraction": 1 }""")]
    [InlineData("""{ "id": "a", "name": "A", "phase": "gas", "color": "#fff" }""")]
    [InlineData("""{ "id": "a", "name": "A", "phase": "gas", "color": "#fff", "molarMass": 1, "structural": true }""")]
    public void RejectsPropertiesThatDoNotFitThePhase(string material) =>
        Assert.Throws<InvalidDataException>(() => Parse(material));

    [Fact]
    public void RejectsUnknownFields() =>
        Assert.Throws<JsonException>(() => Parse(
            """{ "id": "a", "name": "A", "phase": "liquid", "color": "#fff", "density": 1, "densty": 1 }"""));

    [Fact]
    public void RejectsDuplicateIds()
    {
        const string Water = """{ "id": "a", "name": "A", "phase": "liquid", "color": "#fff", "density": 1 }""";
        Assert.Throws<InvalidDataException>(() => Parse($"{Water}, {Water}"));
    }

    private static MaterialCatalog Parse(string materials) =>
        MaterialCatalog.Parse($$"""{ "materials": [ {{materials}} ] }""");
}
