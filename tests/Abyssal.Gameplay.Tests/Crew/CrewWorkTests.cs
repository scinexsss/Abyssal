using System;
using System.Linq;
using Abyssal.Gameplay.Crew;
using Xunit;
using static Abyssal.Gameplay.Tests.Crew.TestWorld;

namespace Abyssal.Gameplay.Tests.Crew;

public class CrewWorkTests
{
    private readonly Colony _colony = new();

    private CrewSystem Crew => _colony.Crew;

    [Fact]
    public void CompletesATaskAfterWalkingToIt()
    {
        var member = Crew.AddMember("Ada", At(0));
        var task = Crew.AddTask("install", At(4), 10);
        CrewTask? completed = null;
        Crew.TaskCompleted += (finished, _) => completed = finished;

        _colony.Run(11.5);
        Assert.Null(completed);

        _colony.Run(1);
        Assert.Same(task, completed);
        Assert.Empty(Crew.Tasks);
        Assert.Null(member.CurrentTask);
        Assert.Equal(At(4), member.Position);
    }

    [Fact]
    public void HandlersCanAddFollowUpWorkAndCrew()
    {
        Crew.AddMember("Ada", At(0));
        Crew.AddTask("dig", At(0), 1);
        Crew.TaskCompleted += (_, _) =>
        {
            Crew.AddTask("install", At(0), 1000);
            Crew.AddMember("Ben", At(0));
        };

        _colony.Run(5);

        Assert.Equal("install", Assert.Single(Crew.Tasks).TypeId);
        Assert.Equal(2, Crew.Members.Count);
    }

    [Fact]
    public void WorkEarnsPointsThatUnlockSkillsInOrder()
    {
        var member = Crew.AddMember("Ada", At(0));
        member.Unlock("baseConstruction");
        Assert.Equal(0, member.SkillPoints);
        Assert.Throws<InvalidOperationException>(() => member.Unlock("excavation"));

        Crew.AddTask("dig", At(0), 1e6);
        _colony.RunUntil(() => member.SkillPoints == 1, 400);
        Assert.False(member.CanUnlock("deepLungs"));

        member.Unlock("excavation");
        Assert.Equal(1.25, member.SkillSpeed("dig", underwater: false));
        Assert.Throws<ArgumentException>(() => member.CanUnlock("juggling"));
    }

    [Fact]
    public void TasksGoToTheMemberWhoseSkillsSuitThem()
    {
        var digger = Crew.AddMember("Ada", At(0));
        var mechanic = Crew.AddMember("Ben", At(0));
        _colony.Teach(digger, "baseConstruction", "excavation");
        _colony.Teach(mechanic, "stationCare", "repairs");

        var repair = Crew.AddTask("repair", At(0), 1000);
        var dig = Crew.AddTask("dig", At(0), 1000);
        _colony.Run(2);

        Assert.Same(mechanic, repair.Worker);
        Assert.Same(digger, dig.Worker);
    }

    [Fact]
    public void EquallySuitedMemberWhoIsCloserTakesTheTask()
    {
        Crew.AddMember("Ada", At(0));
        var near = Crew.AddMember("Ben", At(9));

        var task = Crew.AddTask("dig", At(10), 1000);
        _colony.Run(1);

        Assert.Same(near, task.Worker);
    }

    [Fact]
    public void PriorityOutranksSkillAndDistance()
    {
        var member = Crew.AddMember("Ada", At(0));
        _colony.Teach(member, "baseConstruction", "excavation");
        member.SetPriority("research", TaskPriority.High);

        Crew.AddTask("dig", member.Position, 1000);
        var research = Crew.AddTask("research", At(30), 1000);
        _colony.Run(2);

        Assert.Same(member, research.Worker);
    }

    [Fact]
    public void DisablingATaskTypeStopsThatWorkAndKeepsItsProgress()
    {
        var member = Crew.AddMember("Ada", At(0));
        var task = Crew.AddTask("dig", At(0), 100);
        _colony.Run(50);

        member.SetPriority("dig", TaskPriority.Disabled);
        _colony.Run(5);

        Assert.Null(member.CurrentTask);
        Assert.InRange(task.RemainingWorkSeconds, 45, 55);
    }

    [Fact]
    public void OrderOverridesPriorityAndReplacesTheWorker()
    {
        var ada = Crew.AddMember("Ada", At(0));
        var ben = Crew.AddMember("Ben", At(20));
        ben.SetPriority("dig", TaskPriority.Disabled);
        var task = Crew.AddTask("dig", At(0), 1000);
        _colony.Run(2);
        Assert.Same(ada, task.Worker);

        Crew.Order(ben, task);
        _colony.Run(2);
        Assert.Same(ben, task.Worker);
        Assert.Null(ada.CurrentTask);

        Crew.CancelOrder(ben);
        _colony.Run(2);
        Assert.Same(ada, task.Worker);
    }

    [Fact]
    public void OrderedMemberReturnsToTheTaskAfterEating()
    {
        _colony.World.Limited["food"] = new() { [3] = 1e6 };
        var ada = Crew.AddMember("Ada", At(0));
        Crew.AddMember("Ben", At(0));
        var task = Crew.AddTask("dig", At(0), 1e6);
        Crew.Order(ada, task);

        _colony.RunUntil(() => ada.RecoveringNeed?.Id == "food", 1000);
        Assert.Null(task.Worker);
        _colony.RunUntil(() => task.Worker is not null, 60);

        Assert.Same(ada, task.Worker);
    }

    [Fact]
    public void UnreachableTaskIsIgnoredAndABlockedOneIsReleased()
    {
        var member = Crew.AddMember("Ada", At(0));
        var task = Crew.AddTask("dig", At(20), 10);
        _colony.Run(3);
        Assert.Same(member, task.Worker);

        _colony.World.Walls.Add(15);
        _colony.Run(2);
        Assert.Null(task.Worker);
        Assert.InRange(member.Position.X, 1, 14);

        _colony.World.Walls.Clear();
        _colony.Run(30);
        Assert.Empty(Crew.Tasks);
    }

    [Fact]
    public void CancelledTaskFreesItsWorkerAndCannotBeUsedAgain()
    {
        var member = Crew.AddMember("Ada", At(0));
        var task = Crew.AddTask("dig", At(0), 1000);
        _colony.Run(2);

        Crew.CancelTask(task);

        Assert.Null(member.CurrentTask);
        Assert.Throws<ArgumentException>(() => Crew.Order(member, task));
    }

    [Fact]
    public void TheSameColonyAlwaysPlaysOutTheSameWay()
    {
        Assert.Equal(PlayOut(), PlayOut());

        static string PlayOut()
        {
            var colony = new Colony();
            for (var i = 0; i < 6; i++)
            {
                colony.Crew.AddMember($"Crew {i}", At(i));
            }

            for (var i = 0; i < 60; i++)
            {
                colony.Crew.AddTask(colony.Definitions.TaskTypes[i % 6].Id, At(i % 17), 10 + i);
            }

            colony.Run(300);
            return string.Join("|", colony.Crew.Members.Select(member =>
                $"{member.Position} {member.CurrentTask?.Id} {member.NeedLevel("food")} {member.Stress}"));
        }
    }
}
