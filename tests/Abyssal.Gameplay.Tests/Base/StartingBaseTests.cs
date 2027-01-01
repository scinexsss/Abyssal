using System.IO;
using System.Linq;
using Abyssal.Gameplay.Base;
using Abyssal.Simulation.World;
using Xunit;

namespace Abyssal.Gameplay.Tests.Base;

public class StartingBaseTests
{
    private readonly BaseSite _site = new();

    [Theory]
    [InlineData("organic_reactor", 1)]
    [InlineData("medium_battery", 2)]
    [InlineData("oxygen_synthesizer", 1)]
    [InlineData("medium_plant_pot", 2)]
    [InlineData("small_plant_pot", 2)]
    [InlineData("bed", 3)]
    [InlineData("couch", 1)]
    [InlineData("suit_locker", 1)]
    [InlineData("oxygen_refill_station", 1)]
    [InlineData("observation_window", 2)]
    public void HasEverythingTheGameStartsWith(string fixture, int count) =>
        Assert.Equal(count, _site.Base.Fixtures.Count(placed => placed.Definition.Id == fixture));

    [Fact]
    public void OnlyTheRefillStationTheFloodlightsALadderAndOneLockPanelAreOutside()
    {
        var outside = _site.Base.Fixtures
            .Where(fixture => !fixture.Area.Tiles().All(IsDry))
            .Select(fixture => fixture.Definition.Id);

        Assert.Equal(["floodlight", "floodlight", "ladder", "lock_panel", "oxygen_refill_station"], outside.Order());
    }

    [Fact]
    public void ThePlayerStartsDryOnAFloor()
    {
        var start = _site.Base.PlayerStart;

        Assert.True(IsDry(start));
        Assert.True(_site.IsSolid(start with { Y = start.Y + 1 }));
    }

    [Fact]
    public void AirNeverTouchesTheSeaExceptAtTheHatches()
    {
        var hatches = _site.Base.WaterLock;
        foreach (var tile in _site.Base.Structure.Where(IsDry).Where(tile => !hatches.Chamber.Contains(tile)))
        {
            TilePosition[] neighbors =
            [
                tile with { X = tile.X - 1 }, tile with { X = tile.X + 1 },
                tile with { Y = tile.Y - 1 }, tile with { Y = tile.Y + 1 },
            ];
            Assert.All(neighbors, neighbor => Assert.True(_site.IsSolid(neighbor) || IsDry(neighbor), $"Leak at {neighbor}."));
        }
    }

    [Fact]
    public void KeepsTilesThatFixturesNeed()
    {
        var bed = _site.Base.Fixtures.First(fixture => fixture.Definition.Id == "bed").Area;
        var floor = new TilePosition(bed.X, bed.Bottom);

        Assert.True(_site.Base.IsReserved(new TilePosition(bed.X, bed.Y)));
        Assert.True(_site.Base.IsReserved(floor));
        Assert.False(_site.Base.IsReserved(new TilePosition(bed.X - 1, bed.Y)));
    }

    [Fact]
    public void RejectsAPlanWithAFixtureInAWall()
    {
        var layout = BaseLayout.Load();
        var broken = layout with { Fixtures = [layout.Fixtures[0] with { X = 0 }] };
        var materials = MaterialCatalog.Load();
        var world = TestMap.Load().Generate(materials);

        Assert.Throws<InvalidDataException>(() => broken.Build(world, materials["seawater"], FixtureCatalog.Load(), DecorationCatalog.Load()));
    }

    private bool IsDry(TilePosition tile) => _site.World[tile].IsDry(_site.World.Materials);
}
