using System.Collections.Generic;

namespace Abyssal.Gameplay.Crew;

/// <summary>Matches free crew members to open tasks.</summary>
internal static class TaskAssigner
{
    private readonly record struct Candidate(CrewMember Member, CrewTask Task, TaskPriority Priority, double Score);

    /// <summary>
    /// Compares every free member with every open task before assigning any of them, so that a task goes to
    /// the member it suits best and not to whoever happens to be first in the list.
    /// </summary>
    public static void Assign(
        IEnumerable<CrewMember> freeMembers,
        IReadOnlyCollection<CrewTask> tasks,
        ICrewWorld world,
        double distancePenaltyPerTile)
    {
        var candidates = new List<Candidate>();
        foreach (var member in freeMembers)
        {
            if (member.OrderedTask is { } ordered && world.PathLength(member.Position, ordered.Position) is not null)
            {
                Start(member, ordered);
                continue;
            }

            foreach (var task in tasks)
            {
                var priority = member.Priority(task.TypeId);
                if (task.Worker is not null || task.OrderedMember is not null || priority == TaskPriority.Disabled
                    || !member.IsQualifiedFor(task))
                {
                    continue;
                }

                if (world.PathLength(member.Position, task.Position) is { } distance)
                {
                    var score = member.SkillSpeed(task.TypeId, world.IsUnderwater(task.Position))
                        - (distance * distancePenaltyPerTile);
                    candidates.Add(new Candidate(member, task, priority, score));
                }
            }
        }

        candidates.Sort(Compare);
        foreach (var candidate in candidates)
        {
            if (candidate.Member.CurrentTask is null && candidate.Task.Worker is null)
            {
                Start(candidate.Member, candidate.Task);
            }
        }
    }

    private static void Start(CrewMember member, CrewTask task)
    {
        member.CurrentTask = task;
        member.StepProgress = 0;
        task.Worker = member;
    }

    // The ids settle ties, so that the same colony always makes the same choices.
    private static int Compare(Candidate a, Candidate b)
    {
        var order = b.Priority.CompareTo(a.Priority);
        order = order != 0 ? order : b.Score.CompareTo(a.Score);
        order = order != 0 ? order : a.Task.Id.CompareTo(b.Task.Id);
        return order != 0 ? order : a.Member.Id.CompareTo(b.Member.Id);
    }
}
