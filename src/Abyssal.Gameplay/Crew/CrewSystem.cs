using System;
using System.Collections.Generic;
using System.Linq;
using Abyssal.Gameplay.Base;
using Abyssal.Simulation.World;

namespace Abyssal.Gameplay.Crew;

/// <summary>Runs the crew: their condition, what they decide to do, and doing it.</summary>
public sealed class CrewSystem(CrewDefinitions definitions, ICrewWorld world)
{
    // Absorbs rounding when a level is topped up to exactly full.
    private const double LevelTolerance = 1e-9;

    private readonly List<CrewMember> _members = [];
    private readonly SortedDictionary<int, CrewTask> _tasks = [];
    private readonly Queue<(CrewTask Task, CrewMember Member)> _completedTasks = [];
    private readonly Queue<CrewMember> _deadMembers = [];
    private int _nextMemberId = 1;
    private int _nextTaskId = 1;
    private readonly NeedDefinition _leisureNeed =
        definitions.Needs.First(need => need.Id == definitions.Settings.LeisureNeed);

    private double _secondsUntilDecision;

    private enum TravelResult
    {
        Moving,
        Arrived,
        Blocked,
    }

    /// <summary>Raised when a member has finished a task's work, so that its owner can apply the result.</summary>
    public event Action<CrewTask, CrewMember>? TaskCompleted;

    /// <summary>Raised once when a crew member dies. They stay in <see cref="Members"/>.</summary>
    public event Action<CrewMember>? MemberDied;

    public CrewDefinitions Definitions => definitions;

    public IReadOnlyList<CrewMember> Members => _members;

    public IReadOnlyCollection<CrewTask> Tasks => _tasks.Values;

    /// <param name="name">What the member is called.</param>
    /// <param name="position">The tile they start in.</param>
    /// <param name="suit">Their diving suit. Without one they have a suit with an empty tank.</param>
    public CrewMember AddMember(string name, TilePosition position, DivingSuit? suit = null)
    {
        var member = new CrewMember(_nextMemberId++, name, position, suit ?? new DivingSuit(0), definitions);
        _members.Add(member);
        return member;
    }

    public CrewTask AddTask(
        string typeId,
        TilePosition position,
        double workSeconds,
        string? requiredAbility = null,
        CrewMember? onlyFor = null,
        string? description = null)
    {
        var type = definitions.TaskTypes.FirstOrDefault(type => type.Id == typeId)
            ?? throw new ArgumentException($"Unknown task type '{typeId}'.", nameof(typeId));

        if (requiredAbility is not null && definitions.Abilities.All(ability => ability.Id != requiredAbility))
        {
            throw new ArgumentException($"Unknown ability '{requiredAbility}'.", nameof(requiredAbility));
        }

        if (!double.IsFinite(workSeconds) || workSeconds <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(workSeconds), "A task needs some work to do.");
        }

        var task = new CrewTask(_nextTaskId++, typeId, description ?? type.Name, position, workSeconds)
        {
            RequiredAbility = requiredAbility,
            OnlyFor = onlyFor,
        };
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

        foreach (var member in _members.Where(member => member.IsAlive))
        {
            member.LeisurePosition = member.RecoveringNeed is null && member.CurrentTask is null
                ? world.FindSource(definitions.Settings.LeisureNeed, member, TakenSupplies(member))
                : null;
        }
    }

    private HashSet<TilePosition> TakenSupplies(CrewMember member) =>
        [.. _members.Where(other => other != member).Select(other => other.SupplyPosition).OfType<TilePosition>()];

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
            if (world.FindSource(need.Id, member, TakenSupplies(member)) is { } source)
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
        else if (Travel(member, member.LeisurePosition, seconds) == TravelResult.Arrived
            && member.LeisurePosition is not null)
        {
            member.Refill(_leisureNeed, world, seconds);
        }
    }

    private void Recover(CrewMember member, NeedDefinition need, double seconds)
    {
        var travel = Travel(member, member.RecoveryPosition, seconds);
        if (travel == TravelResult.Blocked)
        {
            member.StopRecovery();
        }

        if (travel != TravelResult.Arrived)
        {
            return;
        }

        if (need.Source == NeedSource.Supplies)
        {
            member.Refill(need, world, seconds);
        }

        var level = member.NeedLevel(need.Id);
        var isFull = level >= member.NeedCapacity(need.Id) - LevelTolerance;
        if (need.Source == NeedSource.Surroundings && member.WearsSuit)
        {
            // They also wait for the tank to fill, or they would soon be back.
            level += member.Suit.OxygenKilograms;
            isFull &= member.Suit.IsFull;
        }

        // A source that runs out stops raising the level, so they give up on it and choose again.
        if (isFull || level <= member.LastRecoveryLevel)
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
        var travel = Travel(member, task.Position, seconds);
        if (travel == TravelResult.Blocked)
        {
            StopWork(member);
        }

        if (travel != TravelResult.Arrived)
        {
            return;
        }

        var speed = member.WorkSpeed(task.TypeId, world.IsUnderwater(task.Position));
        var secondsWorked = Math.Min(seconds, task.RemainingWorkSeconds / speed);
        member.AddExperience(secondsWorked * definitions.Settings.ExperiencePerWorkSecond);
        if (secondsWorked < seconds)
        {
            Remove(task);
            _completedTasks.Enqueue((task, member));
        }
        else
        {
            task.RemainingWorkSeconds -= speed * secondsWorked;
        }
    }

    /// <summary>
    /// Moves towards a tile, or only finishes the step under way when there is no target. A step is never
    /// broken off, so that nobody stops halfway between two tiles.
    /// </summary>
    private TravelResult Travel(CrewMember member, TilePosition? target, double seconds)
    {
        var tiles = member.MoveSpeed(world.IsUnderwater(member.Position)) * seconds;
        while (true)
        {
            if (member.NextPosition is { } next)
            {
                // A diagonal step is longer, so it takes longer.
                var length = Math.Sqrt(
                    Math.Pow(next.X - member.Position.X, 2) + Math.Pow(next.Y - member.Position.Y, 2));
                var left = length * (1 - member.StepProgress);
                if (tiles < left)
                {
                    member.StepProgress += tiles / length;
                    return TravelResult.Moving;
                }

                tiles -= left;
                member.Position = next;
                member.NextPosition = null;
                member.StepProgress = 0;
            }

            if (target is null || member.Position == target)
            {
                return TravelResult.Arrived;
            }

            var result = world.TryStep(member, target.Value, out var step);
            if (result != StepResult.Go)
            {
                return result == StepResult.Wait ? TravelResult.Moving : TravelResult.Blocked;
            }

            member.NextPosition = step;
        }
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
        while (_completedTasks.TryDequeue(out var completed))
        {
            TaskCompleted?.Invoke(completed.Task, completed.Member);
        }

        while (_deadMembers.TryDequeue(out var member))
        {
            MemberDied?.Invoke(member);
        }
    }
}
