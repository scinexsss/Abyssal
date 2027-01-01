using System;
using System.Linq;
using Abyssal.Gameplay.Crew;
using Xunit;
using static Abyssal.Gameplay.Tests.Crew.TestWorld;

namespace Abyssal.Gameplay.Tests.Crew;

public class CrewSkillsTests
{
    private readonly Colony _colony = new();

    private CrewSystem Crew => _colony.Crew;

    [Theory]
    [InlineData("baseConstruction", "welder")]
    [InlineData("diving", "divingSuit")]
    [InlineData("stationCare", "toolkit")]
    public void NewMemberCanStartInAnyTree(string startingPoint, string ability)
    {
        var member = Crew.AddMember("Ada", At(0));

        member.Unlock(startingPoint);

        Assert.Contains(ability, member.Abilities);
    }

    [Fact]
    public void OnlyQualifiedMembersBuildTheBase()
    {
        var unskilled = Crew.AddMember("Ada", At(0));
        var welder = Crew.AddMember("Ben", At(30));
        welder.Unlock("baseConstruction");
        var task = Crew.AddTask("build", At(0), 1000);

        _colony.Run(2);

        Assert.Same(welder, task.Worker);
        Assert.Throws<ArgumentException>(() => Crew.Order(unskilled, task));
        Assert.Same(welder, task.Worker);
    }

    [Fact]
    public void ATaskCanNeedBetterEquipmentThanItsType()
    {
        var member = Crew.AddMember("Ada", At(0));
        var hardRock = Crew.AddTask("dig", At(0), 1000, requiredAbility: "pickaxe");
        _colony.Run(2);
        Assert.Null(hardRock.Worker);

        _colony.Teach(member, "baseConstruction", "excavation");
        _colony.Run(2);

        Assert.Same(member, hardRock.Worker);
        Assert.Throws<ArgumentException>(() => Crew.AddTask("dig", At(0), 1, requiredAbility: "wand"));
    }

    [Fact]
    public void HybridSkillNeedsBothTreesAndHelpsOnlyInWater()
    {
        _colony.World.WaterStartsAt = 100;
        var member = Crew.AddMember("Ada", At(0));
        _colony.Teach(member, "baseConstruction", "structuralWelding", "diving");
        Assert.Throws<TimeoutException>(() => _colony.RunUntil(() => member.CanUnlock("underwaterConstruction"), 5));

        _colony.Teach(member, "deepLungs");
        var dry = member.SkillSpeed("build", underwater: false);
        _colony.Teach(member, "underwaterConstruction");

        Assert.Equal(dry, member.SkillSpeed("build", underwater: false));
        Assert.True(member.SkillSpeed("build", underwater: true) > dry);
        Assert.Contains("underwaterWelder", member.Abilities);
    }

    [Fact]
    public void HybridBeatsASpecialistInWaterButNotInTheDry()
    {
        _colony.World.WaterStartsAt = 100;
        var specialist = Crew.AddMember("Ada", At(99));
        var hybrid = Crew.AddMember("Ben", At(99));
        _colony.Teach(specialist, "baseConstruction", "structuralWelding", "reinforcedHulls");
        _colony.Teach(
            hybrid, "baseConstruction", "structuralWelding", "diving", "deepLungs", "underwaterConstruction");

        var inWater = Crew.AddTask("build", At(100), 1000);
        var inTheDry = Crew.AddTask("build", At(98), 1000);
        _colony.Run(2);

        Assert.Same(hybrid, inWater.Worker);
        Assert.Same(specialist, inTheDry.Worker);
    }

    [Fact]
    public void ExplorationRaisesOxygenCapacityAndSeabedSpeed()
    {
        var member = Crew.AddMember("Ada", At(0));
        var (seabed, walk) = (member.MoveSpeed(underwater: true), member.MoveSpeed(underwater: false));

        _colony.Teach(member, "diving", "deepLungs");
        _colony.Run(10);

        Assert.True(member.MoveSpeed(underwater: true) > seabed);
        Assert.Equal(walk, member.MoveSpeed(underwater: false));
        Assert.Equal(1.25 * CrewMember.FullLevel, member.NeedCapacity("oxygen"));
        Assert.Equal(member.NeedCapacity("oxygen"), member.NeedLevel("oxygen"), 6);
    }

    [Fact]
    public void WalkingTheSeabedTakesLongerThanWalkingInside()
    {
        _colony.World.WaterStartsAt = 0;
        var member = Crew.AddMember("Ada", At(0));
        Crew.AddTask("dig", At(100), 1000);

        _colony.Run(20);

        Assert.Equal(24, member.Position.X, 1.0);
    }

    [Fact]
    public void PointsStopAtTheLimitSoNobodyLearnsEverything()
    {
        var member = Crew.AddMember("Ada", At(0));
        Crew.AddTask("dig", At(0), 1e6);

        _colony.Run(300 * 15);

        Assert.Equal(_colony.Definitions.Settings.MaxSkillPoints, member.SkillPoints);
        Assert.True(_colony.Definitions.Skills.Sum(skill => skill.Cost) > member.SkillPoints);
    }
}
