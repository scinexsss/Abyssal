using System;
using System.Collections.Generic;
using System.Linq;
using Abyssal.Simulation.World;

namespace Abyssal.Gameplay.Crew;

/// <summary>Runs the crew: their condition, what they decide to do, and doing it.</summary>
public sealed class CrewSystem(CrewDefinitions definitions, ICrewWorld world)
{
    // Absorbs rounding when a level is topped up to exactly full.
    private const double LevelTolerance = 1e-9;

    private readonly List<CrewMember> _members = [];
    private readonly SortedDictionary<int, CrewTask> _tasks = [];
    private readonly Queue<CrewTask> _completedTasks = [];
    private readonly Queue<CrewMember> _deadMembers = [];
    private int _nextMemberId = 1;
    private int _nextTaskId = 1;
    private double _secondsUntilDecision;

    /// <summary>Raised when a task's work is finished, so that its owner can apply the result.</summary>
    public event Action<CrewTask>? TaskCompleted;

    /// <summary>Raised once when a crew member dies. They stay in <see cref="Members"/>.</summary>
    public event Action<CrewMember>? MemberDied;

    public IReadOnlyList<CrewMember> Members => _members;

    public IReadOnlyCollection<CrewTask> Tasks => _tasks.Values;

    public CrewMember AddMember(string name, TilePosition position)
    {
        var member = new CrewMember(_nextMemberId++, name, position, definitions);
        _members.Add(member);
        return member;
    }

    public CrewTask AddTask(string typeId, TilePosition position, double workSeconds, string? requiredAbility = null)
    {
        if (definitions.TaskTypes.All(type => type.Id != typeId))
        {
            throw new ArgumentException($"Unknown task type '{typeId}'.", nameof(typeId));
        }

        if (requiredAbility is not null && definitions.Abilities.All(ability => ability.Id != requiredAbility))
        {
            throw new ArgumentException($"Unknown ability '{requiredAbility}'.", nameof(requiredAbility));
        }

        if (!double.IsFinite(workSeconds) || workSeconds <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(workSeconds), "A task needs some work to do.");
        }

        var task = new CrewTask(_nextTaskId++, typeId, position, workSeconds, requiredAbility);
        _tasks.Add(task.Id, task);
        return task;
    }

    public void CancelTask(CrewTask task)
    {
        RequireOpen(task);
        Remove(task);
    }

    /// <summary>
    /// Has a crew member do a task next, whatever their priorities say. Their needs still come first, and
    /// they return to the task afterwards.
    /// </summary>
    public void Order(CrewMember member, CrewTask task)
    {
        RequireOpen(task);
        if (!_members.Contains(member) || !member.IsAlive)
        {
            throw new ArgumentException($"{member.Name} cannot take orders.", nameof(member));
        }

        if (!member.IsQualifiedFor(task))
        {
            throw new ArgumentException($"{member.Name} lacks a skill that task {task.Id} needs.", nameof(member));
        }

        if (task.OrderedMember is { } previous)
        {
            CancelOrder(previous);
        }

        CancelOrder(member);
        member.OrderedTask = task;
        task.OrderedMember = member;
        if (task.Worker != member)
        {
            StopWork(member);
            if (task.Worker is { } worker)
            {
                StopWork(worker);
            }
        }
    }

    /// <summary>Lets a crew member choose for themselves again, and opens the ordered task to everyone.</summary>
    public void CancelOrder(CrewMember member)
    {
        if (member.OrderedTask is { } task)
        {
            task.OrderedMember = null;
            member.OrderedTask = null;
        }
    }

    /// <summary>Advances the crew by one fixed simulation step.</summary>
    public void Advance(double seconds)
    {
        if (!double.IsFinite(seconds) || seconds <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(seconds));
        }

        foreach (var member in _members.Where(member => member.IsAlive))
        {
            member.AdvanceCondition(world, seconds);
            if (!member.IsAlive)
            {
                HandleDeath(member);
            }
        }

        _secondsUntilDecision -= seconds;
        if (_secondsUntilDecision <= 0)
        {
            _secondsUntilDecision += Math.Max(seconds, definitions.Settings.DecisionIntervalSeconds);
            Decide();
        }

        foreach (var member in _members.Where(member => member.IsAlive))
        {
            Act(member, seconds);
        }

        RaiseEvents();
    }

    private void Decide()
    {
        foreach (var member in _members.Where(member => member.IsAlive))
        {
            ChooseRecovery(member);
            if (member.CurrentTask is { } task && !MayContinue(member, task))
            {
                StopWork(member);
            }
        }

        TaskAssigner.Assign(
            _members.Where(IsFree), _tasks.Values, world, definitions.Settings.DistancePenaltyPerTile);
    }

    private static bool IsFree(CrewMember member) =>
        member.IsAlive && !member.IsOnStressBreak && member.RecoveringNeed is null && member.CurrentTask is null;

    private static bool MayContinue(CrewMember member, CrewTask task) =>
        member.RecoveringNeed is null
        && !member.IsOnStressBreak
        && (task.OrderedMember == member || member.Priority(task.TypeId) != TaskPriority.Disabled);

    private void ChooseRecovery(CrewMember member)
    {
        // Only low air interrupts a meal. Otherwise two low needs would send someone back and forth.
        var needsAir = definitions.Needs.Any(need => need.Source == NeedSource.Surroundings && IsLow(member, need));
        if (member.RecoveringNeed is not null && !needsAir)
        {
            return;
        }

        var lowNeeds = definitions.Needs
            .Where(need => IsLow(member, need))
            .OrderBy(need => SecondsToLive(member, need));
        foreach (var need in lowNeeds)
        {
            if (world.FindSource(need.Id, member.Position) is { } source)
            {
                member.StartRecovery(need, source);
                return;
            }
        }
    }

    private static bool IsLow(CrewMember member, NeedDefinition need) => member.NeedLevel(need.Id) < need.SeekBelow;

    private static double SecondsToLive(CrewMember member, NeedDefinition need) =>
        (member.NeedLevel(need.Id) / need.DepletionPerSecond)
        + (need.DamagePerSecondWhenEmpty > 0 ? member.Health / need.DamagePerSecondWhenEmpty : double.PositiveInfinity);

    private void Act(CrewMember member, double seconds)
    {
        if (member.RecoveringNeed is { } need)
        {
            Recover(member, need, seconds);
        }
        else if (member.CurrentTask is { } task)
        {
            Work(member, task, seconds);
        }
    }

    private void Recover(CrewMember member, NeedDefinition need, double seconds)
    {
        if (!MoveTowards(member, member.RecoveryPosition, seconds))
        {
            member.StopRecovery();
            return;
        }

        if (member.Position != member.RecoveryPosition)
        {
            return;
        }

        if (need.Source == NeedSource.Supplies)
        {
            member.Refill(need, world, seconds);
        }

        // A source that runs out stops raising the level, so they give up on it and choose again.
        var level = member.NeedLevel(need.Id);
        if (level >= member.NeedCapacity(need.Id) - LevelTolerance || level <= member.LastRecoveryLevel)
        {
            member.StopRecovery();
        }
        else
        {
            member.LastRecoveryLevel = level;
        }
    }

    private void Work(CrewMember member, CrewTask task, double seconds)
    {
        if (!MoveTowards(member, task.Position, seconds))
        {
            StopWork(member);
            return;
        }

        if (member.Position != task.Position)
        {
            return;
        }

        var speed = member.WorkSpeed(task.TypeId, world.IsUnderwater(task.Position));
        var secondsWorked = Math.Min(seconds, task.RemainingWorkSeconds / speed);
        member.AddExperience(secondsWorked * definitions.Settings.ExperiencePerWorkSecond);
        if (secondsWorked < seconds)
        {
            Remove(task);
            _completedTasks.Enqueue(task);
        }
        else
        {
            task.RemainingWorkSeconds -= speed * secondsWorked;
        }
    }

    /// <summary>Walks towards a tile. Returns false when the way is blocked.</summary>
    private bool MoveTowards(CrewMember member, TilePosition target, double seconds)
    {
        if (member.Position == target)
        {
            return true;
        }

        member.StepProgress += member.MoveSpeed(world.IsUnderwater(member.Position)) * seconds;
        while (member.StepProgress >= 1 && member.Position != target)
        {
            if (world.NextStep(member.Position, target) is not { } next)
            {
                return false;
            }

            member.Position = next;
            member.StepProgress -= 1;
        }

        return true;
    }

    private void HandleDeath(CrewMember member)
    {
        StopWork(member);
        member.StopRecovery();
        CancelOrder(member);
        _deadMembers.Enqueue(member);
    }

    private void Remove(CrewTask task)
    {
        if (task.Worker is { } worker)
        {
            StopWork(worker);
        }

        if (task.OrderedMember is { } ordered)
        {
            CancelOrder(ordered);
        }

        _tasks.Remove(task.Id);
    }

    private static void StopWork(CrewMember member)
    {
        if (member.CurrentTask is { } task)
        {
            task.Worker = null;
            member.CurrentTask = null;
            member.StepProgress = 0;
        }
    }

    private void RequireOpen(CrewTask task)
    {
        if (!_tasks.TryGetValue(task.Id, out var open) || open != task)
        {
            throw new ArgumentException($"Task {task.Id} is not open.", nameof(task));
        }
    }

    // Raised after the crew has been updated, so that handlers can safely add members and tasks.
    private void RaiseEvents()
    {
        while (_completedTasks.TryDequeue(out var task))
        {
            TaskCompleted?.Invoke(task);
        }

        while (_deadMembers.TryDequeue(out var member))
        {
            MemberDied?.Invoke(member);
        }
    }
}
