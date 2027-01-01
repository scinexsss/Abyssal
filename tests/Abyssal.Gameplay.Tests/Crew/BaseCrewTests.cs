using System;
using System.Linq;
using Abyssal.Gameplay.Base;
using Abyssal.Gameplay.Crew;
using Abyssal.Gameplay.Player;
using Abyssal.Gameplay.Tests.Base;
using Abyssal.Gameplay.Wildlife;
using Abyssal.Simulation.World;
using Xunit;

namespace Abyssal.Gameplay.Tests.Crew;

/// <summary>The game's own crew, living in the game's own base.</summary>
public class BaseCrewTests
{
    private const double Step = 1.0 / 60;

    private readonly BaseSite _site = new();
    private readonly OceanLife _ocean;
    private readonly LockOperator _lock;
    private readonly BaseCrew _crew;

    public BaseCrewTests()
    {
        _ocean = new OceanLife(WildlifeDefinitions.Load(), _site.World, _site.Base);
        _lock = new LockOperator(_site.Base.WaterLock);
        _crew = new BaseCrew(
            BaseCrewPlan.Load(), CrewDefinitions.LoadDefault(), PlayerSettings.Load(),
            _site.World, _site.Base, _ocean, _site.Breathing, _lock);
    }

    private CrewMember Mara => _crew.System.Members[0];

    private CrewMember Tomas => _crew.System.Members[1];

    private TilePosition Outside
    {
        get
        {
            var x = _site.Find("oxygen_refill_station").Area.X + 6;
            return new TilePosition(x, _site.World.GroundRow(x) - 1);
        }
    }

    [Fact]
    public void TheBaseKeepsRunningForAnHour()
    {
        var lowestOxygen = double.MaxValue;
        var emptySeconds = 0.0;
        for (var i = 0; i < 3600 / Step; i++)
        {
            Advance();
            lowestOxygen = Math.Min(lowestOxygen, _site.Base.Air.OxygenKilograms / _site.Base.Air.FullOxygenKilograms);
            emptySeconds += _site.Base.Power.Kilojoules <= 0 ? Step : 0;
        }

        Assert.All(_crew.System.Members, member =>
        {
            Assert.Equal(CrewMember.FullLevel, member.Health);
            Assert.False(member.WearsSuit);
            Assert.InRange(member.Stress, 0, 30);
        });
        Assert.All(_site.Base.Fixtures, fixture => Assert.False(fixture.Upkeep?.IsBroken ?? false));
        Assert.InRange(lowestOxygen, 0.5, 1);
        Assert.Equal(0, emptySeconds);
    }

    [Fact]
    public void SomeoneMaintainsAWornMachine()
    {
        var machines = _site.Base.Fixtures.Select(fixture => fixture.Upkeep).OfType<Upkeep>().ToArray();
        RunUntil(() => machines.Any(upkeep => upkeep.Condition < 0.7), 3600);
        var worn = machines.MinBy(upkeep => upkeep.Condition)!;

        RunUntil(() => worn.Condition > 0.99, 120);
    }

    [Fact]
    public void TheyHarvestPotsForTheReactor()
    {
        var reactor = _site.Find("organic_reactor").Reactor!;
        RunUntil(() => Mara.OrganicMaterialKilograms > 0, 600);
        var fuel = reactor.FuelKilograms;

        RunUntil(() => reactor.FuelKilograms > fuel, 60);

        Assert.Equal(0, Mara.OrganicMaterialKilograms);
    }

    [Fact]
    public void TheDiverGathersWildPlantsWhenThePotsAreNotGrown()
    {
        RunUntil(() => Tomas.OrganicMaterialKilograms > 0, 120);

        Assert.Contains(_ocean.Plants, wild => !wild.Plant.IsGrown);
        RunUntil(() => Tomas.OrganicMaterialKilograms == 0, 240);
        Assert.InRange(_site.Find("organic_reactor").Reactor!.FuelKilograms, 25, 40);
    }

    [Fact]
    public void TheySleepInABedEachAndSitOnSeparateSeats()
    {
        var beds = new TilePosition?[2];
        for (var i = 0; i < 1500 / Step; i++)
        {
            Advance();
            foreach (var (index, member) in _crew.System.Members.Index())
            {
                if (member.NeedInUse?.Id == "rest")
                {
                    beds[index] = member.Position;
                    Assert.Equal("bed", _site.Base.FixtureAt(member.Position)?.Definition.Id);
                }
            }

            if (Mara.NeedInUse is not null && Tomas.NeedInUse is not null)
            {
                Assert.NotEqual(Mara.Position, Tomas.Position);
            }
        }

        Assert.All(beds, bed => Assert.NotNull(bed));
        Assert.NotEqual(beds[0], beds[1]);
    }

    [Fact]
    public void WorkOutsideTakesASuitAndTheWaterLock()
    {
        var job = _crew.System.AddTask("explore", Outside, 5);

        RunUntil(() => Tomas.IsWorking && Tomas.CurrentTask == job, 120);
        Assert.True(Tomas.WearsSuit);
        Assert.Equal(WaterLockState.Flooded, _site.Base.WaterLock.State);

        RunUntil(() => !Tomas.WearsSuit, 120);
        Assert.True(_site.Base.IsInside(Tomas.Position));
        Assert.Equal(CrewMember.FullLevel, Tomas.Health);
    }

    [Fact]
    public void LongWorkOutsideGetsDoneWithBreaksForOxygen()
    {
        var job = _crew.System.AddTask("explore", Outside, 400);

        RunUntil(() => !_crew.System.Tasks.Contains(job), 1500);

        Assert.Equal(CrewMember.FullLevel, Tomas.Health);
    }

    [Fact]
    public void TwoPeopleCanPassTheLockInOppositeDirections()
    {
        Mara.Suit.PutOn();
        Mara.Position = Outside;
        _site.Base.WaterLock.TryCycle();
        _site.Run(5);
        _crew.System.AddTask("explore", Outside, 20);

        RunUntil(() => Tomas.IsWorking && Tomas.WearsSuit && !Mara.WearsSuit, 120);
    }

    [Fact]
    public void TheLockIsNotSafeWhileSomeoneIsInAHatchOrWithoutASuit()
    {
        Assert.True(_lock.IsSafeToCycle);

        Mara.Position = new TilePosition(_site.Base.WaterLock.InnerHatch.X, _site.Base.WaterLock.InnerHatch.Bottom - 1);
        Assert.False(_lock.IsSafeToCycle);

        Mara.Position = new TilePosition(_site.Base.WaterLock.Chamber.X, _site.Base.WaterLock.Chamber.Bottom - 1);
        Assert.False(_lock.IsSafeToCycle);

        Mara.Suit.PutOn();
        Assert.True(_lock.IsSafeToCycle);
    }

    [Fact]
    public void NobodyWalksThroughWallsOrHatches()
    {
        _crew.System.AddTask("explore", Outside, 5);
        for (var i = 0; i < 300 / Step; i++)
        {
            Advance();
            Assert.All(_crew.System.Members, member => Assert.Null(_site.World.SolidAt(member.Position)));
            Assert.All(_crew.System.Members, member => Assert.True(
                member.WearsSuit || _site.World[member.Position].IsDry(_site.World.Materials)));
        }
    }

    [Fact]
    public void TheyStayOnTheGroundOutside()
    {
        for (var i = 0; i < 300 / Step; i++)
        {
            Advance();

            // Climbing a ledge of two tiles takes them one tile off the ground.
            var feet = Tomas.Position;
            Assert.Contains([1, 2], height =>
                _site.World.SolidAt(feet with { Y = feet.Y + height }) is not null || _site.Base.IsClimbable(feet));
        }
    }

    [Fact]
    public void WildPlantsInTheirReachCanBeWalkedTo()
    {
        RunUntil(() => Tomas.WearsSuit && !_site.Base.IsInside(Tomas.Position), 120);
        var world = new BaseCrewWorld(
            CrewDefinitions.LoadDefault(), PlayerSettings.Load(), _site.World, _site.Base, _site.Breathing, _lock);
        var start = _site.Base.WaterLock.OuterHatch.X;
        var near = _ocean.Plants.Where(wild => wild.Tile.X > start && wild.Tile.X < start + 35).ToArray();

        Assert.NotEmpty(near);
        Assert.All(near, wild => Assert.NotNull(world.PathLength(Tomas, wild.Tile)));
    }

    [Theory]
    [InlineData(2, true)]
    [InlineData(3, false)]
    public void TheyClimbLedgesOfTwoTilesOutside(int height, bool canClimb)
    {
        Tomas.Suit.PutOn();
        Tomas.Position = Outside;
        var top = new TilePosition(Outside.X + 1, Outside.Y - height);
        for (var y = Outside.Y; y > top.Y; y--)
        {
            _site.World.TryPlace(top with { Y = y }, _site.World.Materials["basalt"], out _);
        }

        // Further on, the ground must not offer a way around.
        for (var y = top.Y; y > top.Y - 20; y--)
        {
            _site.World.TryPlace(new TilePosition(top.X + 1, y), _site.World.Materials["basalt"], out _);
        }

        var world = new BaseCrewWorld(
            CrewDefinitions.LoadDefault(), PlayerSettings.Load(), _site.World, _site.Base, _site.Breathing, _lock);

        Assert.Equal(canClimb, world.PathLength(Tomas, top) is not null);
    }

    private void Advance()
    {
        _site.Base.Advance(Step);
        _ocean.Advance(default, isSwimming: false, Step);
        _crew.Advance(Step);
    }

    private void RunUntil(Func<bool> done, double limitSeconds)
    {
        for (var elapsed = 0.0; !done(); elapsed += Step)
        {
            Assert.True(elapsed < limitSeconds, $"Did not happen within {limitSeconds} seconds.");
            Advance();
        }
    }
}
