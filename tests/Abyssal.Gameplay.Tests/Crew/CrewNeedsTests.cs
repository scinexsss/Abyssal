using System.Collections.Generic;
using System.Linq;
using Abyssal.Gameplay.Crew;
using Xunit;
using static Abyssal.Gameplay.Tests.Crew.TestWorld;

namespace Abyssal.Gameplay.Tests.Crew;

public class CrewNeedsTests
{
    [Fact]
    public void SuppliedCrewStayHealthyForDays()
    {
        var colony = new Colony();
        var member = colony.Crew.AddMember("Ada", "builder", At(0));

        colony.Run(6000);

        Assert.Equal(CrewMember.FullLevel, member.Health);
        Assert.Equal(0, member.Stress);
    }

    [Fact]
    public void HungryMemberLeavesWorkToEatThenReturns()
    {
        var colony = new Colony();
        colony.World.Limited["food"] = new() { [5] = 1000 };
        var member = colony.Crew.AddMember("Ada", "builder", At(0));
        var task = colony.Crew.AddTask("build", At(0), 100000);

        colony.RunUntil(() => member.RecoveringNeed?.Id == "food", 1000);
        Assert.Null(member.CurrentTask);
        Assert.Null(task.Worker);

        colony.RunUntil(() => member.RecoveringNeed is null, 60);
        Assert.Equal(At(5), member.Position);
        Assert.Equal(CrewMember.FullLevel, member.NeedLevel("food"), 0.5);

        colony.RunUntil(() => member.Position == At(0) && member.CurrentTask == task, 60);
    }

    [Fact]
    public void FoodEatenEqualsFoodTakenFromTheWorld()
    {
        var colony = new Colony();
        var stock = new Dictionary<int, double> { [0] = 50 };
        colony.World.Limited["food"] = stock;
        var member = colony.Crew.AddMember("Ada", "builder", At(0));
        const double Seconds = 1000;

        colony.Run(Seconds);

        var depletion = colony.Definitions.Needs.Single(need => need.Id == "food").DepletionPerSecond;
        Assert.Equal(50, stock[0] + colony.World.TotalTaken, 6);
        Assert.Equal(
            CrewMember.FullLevel - (depletion * Seconds) + colony.World.TotalTaken, member.NeedLevel("food"), 6);
        Assert.InRange(colony.World.TotalTaken, 1, 50);
    }

    [Fact]
    public void MemberShortOfOxygenGoesWhereTheyCanBreathe()
    {
        var colony = new Colony();
        colony.World.Limited["oxygen"] = new() { [10] = 1e9 };
        var member = colony.Crew.AddMember("Ada", "builder", At(0));
        colony.Crew.AddTask("dig", At(0), 100000);

        colony.RunUntil(() => member.Position == At(10), 100);
        colony.RunUntil(() => member.CurrentTask is not null, 30);

        Assert.True(member.IsAlive);
        Assert.Equal(CrewMember.FullLevel, member.Health);
    }

    [Fact]
    public void LowOxygenInterruptsAMeal()
    {
        var colony = new Colony();
        colony.World.Limited["food"] = new() { [300] = 1000 };
        colony.World.Limited["oxygen"] = new() { [0] = 1e9 };
        var member = colony.Crew.AddMember("Ada", "builder", At(0));

        colony.RunUntil(() => member.RecoveringNeed?.Id == "food", 1000);
        colony.RunUntil(() => member.RecoveringNeed?.Id == "oxygen", 100);
        colony.RunUntil(() => member.Position == At(0), 100);

        Assert.True(member.IsAlive);
    }

    [Fact]
    public void ExhaustedSourceIsLeftForAnother()
    {
        var colony = new Colony();
        colony.World.Limited["food"] = new() { [1] = 5, [8] = 1000 };
        var member = colony.Crew.AddMember("Ada", "builder", At(0));

        colony.RunUntil(() => member.Position == At(8), 1000);
        colony.RunUntil(() => member.RecoveringNeed is null, 60);

        Assert.Equal(CrewMember.FullLevel, member.NeedLevel("food"), 0.5);
    }

    [Fact]
    public void MemberWithoutOxygenDiesOnceAndReleasesTheirTask()
    {
        var colony = new Colony();
        colony.World.Limited["oxygen"] = [];
        var member = colony.Crew.AddMember("Ada", "builder", At(0));
        var task = colony.Crew.AddTask("dig", At(0), 100000);
        colony.Crew.Order(member, task);
        var deaths = 0;
        colony.Crew.MemberDied += _ => deaths++;

        colony.Run(300);

        Assert.False(member.IsAlive);
        Assert.Equal(1, deaths);
        Assert.Null(task.Worker);
        Assert.Null(task.OrderedMember);
        Assert.Throws<System.ArgumentException>(() => colony.Crew.Order(member, task));
    }

    [Fact]
    public void StressSlowsWorkThenStopsItUntilTheyCalmDown()
    {
        // Hunger is harmless here, so that only its stress matters.
        var colony = new Colony(definitions => definitions with
        {
            Needs = [.. definitions.Needs.Select(need => need with { DamagePerSecondWhenEmpty = 0 })],
        });
        var stock = new Dictionary<int, double>();
        colony.World.Limited["food"] = stock;
        var member = colony.Crew.AddMember("Ada", "builder", At(0));
        colony.Crew.AddTask("dig", At(0), 1e6);

        colony.RunUntil(() => member.Stress > 50, 3000);
        Assert.NotNull(member.CurrentTask);
        Assert.True(member.WorkSpeed("dig") < member.SkillSpeed("dig"));

        colony.RunUntil(() => member.IsOnStressBreak, 3000);
        colony.Run(2);
        Assert.Null(member.CurrentTask);

        stock[0] = 1e6;
        colony.RunUntil(() => member.CurrentTask is not null, 3000);
        Assert.Equal(colony.Definitions.Settings.StressBreakEndsAt, member.Stress, 0.5);
    }
}
