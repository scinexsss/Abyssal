using System.Linq;
using System.Numerics;
using Abyssal.Gameplay.Crew;
using Abyssal.Gameplay.Player;
using Abyssal.Gameplay.Tests.Base;
using Abyssal.Gameplay.Wildlife;
using Abyssal.Simulation.World;
using Xunit;

namespace Abyssal.Gameplay.Tests.Wildlife;

public class OceanLifeTests
{
    private static readonly Vector2 FarAway = new(-1000, -1000);

    private readonly BaseSite _site = new();
    private readonly OceanLife _ocean;

    public OceanLifeTests() => _ocean = CreateOcean();

    [Fact]
    public void ANewWorldHasEveryFishAndEnoughPlants()
    {
        var definitions = WildlifeDefinitions.Load();

        Assert.Equal(definitions.Fish.Sum(species => species.Count), _ocean.Fish.Count);
        Assert.All(definitions.Plants, species =>
            Assert.InRange(_ocean.Plants.Count(plant => plant.Species.Id == species.Id), 10, species.Count));
    }

    [Fact]
    public void FishStayInOpenWaterAndKeepMoving()
    {
        var start = _ocean.Fish.Select(fish => fish.Position).ToArray();

        for (var i = 0; i < 60 * 120; i++)
        {
            _ocean.Advance(FarAway, isInWater: false, 1 / 60.0);
            if (i % 30 == 0)
            {
                Assert.All(_ocean.Fish, fish => Assert.True(_ocean.IsOpenWater(fish.Position), $"{fish.Species.Name} at {fish.Position}"));
            }
        }

        var moved = _ocean.Fish.Zip(start, (fish, from) => Vector2.Distance(fish.Position, from)).Count(distance => distance > 1);
        Assert.True(moved > _ocean.Fish.Count * 0.8, $"Only {moved} fish moved.");
    }

    [Fact]
    public void TheSameSeedGivesTheSameLife()
    {
        var other = CreateOcean();
        Run(_ocean, 20);
        Run(other, 20);

        Assert.Equal(_ocean.Fish.Select(fish => fish.Position), other.Fish.Select(fish => fish.Position));
        Assert.Equal(_ocean.Plants.Select(plant => plant.Tile), other.Plants.Select(plant => plant.Tile));
    }

    [Fact]
    public void FishFleeOnlyFromADiver()
    {
        var fish = _ocean.Fish[0];
        var beside = fish.Position + new Vector2(1, 0);

        _ocean.Advance(beside, isInWater: false, 0.5);
        Assert.True(fish.Velocity.Length() <= fish.Species.CruiseSpeed + 0.01f);

        beside = fish.Position + new Vector2(1, 0);
        for (var i = 0; i < 60; i++)
        {
            _ocean.Advance(beside, isInWater: true, 1 / 60.0);
        }

        Assert.True(Vector2.Distance(beside, fish.Position) > 1.5);
    }

    [Theory]
    [InlineData("glintfin")]
    [InlineData("mudback")]
    public void ADiverWhoWalksTheSeabedCanCatchEveryFish(string species)
    {
        // A heavy suit's pace and an arm's reach, as the character and WildlifeControls have them.
        const float walkSpeed = 2.6f;
        const float reach = 1.6f;
        const int secondsToTry = 90;

        var x = _site.World.Width * 0.75f;
        for (var i = 0; i < secondsToTry * 60; i++)
        {
            var diver = new Vector2(x, _site.World.GroundRow((int)x) - 1);
            var nearest = _ocean.Fish.Where(fish => fish.Species.Id == species).MinBy(fish => Vector2.Distance(fish.Position, diver))!;
            if (Vector2.Distance(nearest.Position, diver) < reach)
            {
                return;
            }

            x += float.Clamp(nearest.Position.X - x, -walkSpeed / 60, walkSpeed / 60);
            _ocean.Advance(diver, isInWater: true, 1 / 60.0);
        }

        Assert.Fail($"No {species} came within reach in {secondsToTry} seconds.");
    }

    [Fact]
    public void ACaughtFishIsReplacedFarFromThePlayer()
    {
        var player = CreatePlayer();
        var fish = _ocean.Fish[0];
        var place = fish.Position;
        var count = _ocean.Fish.Count;
        Fish? added = null;
        _ocean.FishAdded += newFish => added = newFish;

        player.Catch(fish, _ocean);
        player.Catch(fish, _ocean);
        Assert.Equal(fish.Species.Kilograms, player.OrganicMaterialKilograms);
        Assert.Equal(count - 1, _ocean.Fish.Count);

        for (var i = 0; i < 60 && added is null; i++)
        {
            _ocean.Advance(place, isInWater: false, 1);
        }

        Assert.NotNull(added);
        Assert.Equal(count, _ocean.Fish.Count);
        Assert.True(Vector2.Distance(place, added.Position) > 35);
    }

    [Fact]
    public void AFullLoadLeavesTheFishAlone()
    {
        var player = CreatePlayer();
        foreach (var plant in _ocean.Plants)
        {
            player.Harvest(plant.Plant);
        }

        var count = _ocean.Fish.Count;
        player.Catch(_ocean.Fish[0], _ocean);

        Assert.Equal(20, player.OrganicMaterialKilograms);
        Assert.Equal(count, _ocean.Fish.Count);
    }

    [Fact]
    public void DiggingThePlantsGroundRemovesIt()
    {
        var plant = _ocean.Plants[0];
        WildPlant? removed = null;
        _ocean.PlantRemoved += gone => removed = gone;

        _site.World.TryDig(plant.Tile with { Y = plant.Tile.Y + 1 }, out _);
        Run(_ocean, 1);

        Assert.Same(plant, removed);
        Assert.DoesNotContain(plant, _ocean.Plants);
    }

    private OceanLife CreateOcean() => new(WildlifeDefinitions.Load(), _site.World, _site.Base);

    private PlayerState CreatePlayer() => new(
        PlayerSettings.Load(), CrewDefinitions.LoadDefault(), _site.World, _site.World.Materials["oxygen"], _site.Base);

    private static void Run(OceanLife ocean, int seconds)
    {
        for (var i = 0; i < seconds * 60; i++)
        {
            ocean.Advance(FarAway, isInWater: false, 1 / 60.0);
        }
    }
}
