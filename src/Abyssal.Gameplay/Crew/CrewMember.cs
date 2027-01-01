using System;
using System.Collections.Generic;
using System.Linq;
using Abyssal.Gameplay.Base;
using Abyssal.Simulation.World;

namespace Abyssal.Gameplay.Crew;

public enum TaskPriority
{
    Disabled,
    VeryLow,
    Low,
    Normal,
    High,
    VeryHigh,
}

/// <summary>The state of one crew member, and the choices the player makes for them.</summary>
public sealed class CrewMember : IPerson
{
    /// <summary>Health, stress and unimproved needs all run from 0 to this value.</summary>
    public const double FullLevel = 100;

    private readonly CrewDefinitions _definitions;
    private readonly Dictionary<string, double> _needLevels;
    private readonly Dictionary<string, TaskPriority> _priorities;
    private readonly Dictionary<string, double> _needCapacities;
    private readonly Dictionary<string, double> _skillSpeeds;
    private readonly Dictionary<string, double> _underwaterBonuses;
    private readonly HashSet<string> _unlockedSkills = [];
    private readonly HashSet<string> _abilities = [];
    private readonly NeedDefinition _leisureNeed;
    private double _seabedSpeedFactor = 1;
    private double _experience;
    private int _pointsEarned;

    internal CrewMember(int id, string name, TilePosition position, DivingSuit suit, CrewDefinitions definitions)
    {
        Id = id;
        Name = name;
        Position = position;
        Suit = suit;
        _definitions = definitions;
        _needLevels = definitions.Needs.ToDictionary(need => need.Id, _ => FullLevel);
        _needCapacities = definitions.Needs.ToDictionary(need => need.Id, _ => FullLevel);
        _priorities = definitions.TaskTypes.ToDictionary(type => type.Id, _ => TaskPriority.Normal);
        _skillSpeeds = definitions.TaskTypes.ToDictionary(type => type.Id, _ => 1.0);
        _underwaterBonuses = definitions.TaskTypes.ToDictionary(type => type.Id, _ => 0.0);
        _leisureNeed = definitions.Needs.First(need => need.Id == definitions.Settings.LeisureNeed);
        _pointsEarned = definitions.Settings.StartingSkillPoints;
        SkillPoints = _pointsEarned;
    }

    public int Id { get; }

    public string Name { get; }

    /// <summary>The tile they are in. While they move, this is the tile they are leaving.</summary>
    public TilePosition Position { get; internal set; }

    /// <summary>The tile they are moving to, or null while they stand still.</summary>
    public TilePosition? NextPosition { get; internal set; }

    /// <summary>Share of the way to <see cref="NextPosition"/>, from 0 to 1.</summary>
    public double StepProgress { get; internal set; }

    public DivingSuit Suit { get; }

    public bool WearsSuit => Suit.IsWorn;

    /// <summary>Organic material they are carrying.</summary>
    public double OrganicMaterialKilograms { get; internal set; }

    public double Health { get; private set; } = FullLevel;

    public bool IsAlive => Health > 0;

    public double Stress { get; private set; }

    /// <summary>True while too stressed to work. They still look after their own needs.</summary>
    public bool IsOnStressBreak { get; private set; }

    public int SkillPoints { get; private set; }

    public IReadOnlySet<string> UnlockedSkills => _unlockedSkills;

    /// <summary>What their skills let them use.</summary>
    public IReadOnlySet<string> Abilities => _abilities;

    public CrewTask? CurrentTask { get; internal set; }

    /// <summary>The need they have stopped work to refill, if any.</summary>
    public NeedDefinition? RecoveringNeed { get; private set; }

    internal CrewTask? OrderedTask { get; set; }

    /// <summary>Whether they are at their task's place and doing it.</summary>
    public bool IsWorking => CurrentTask is { } task && IsAt(task.Position);

    /// <summary>The need they are refilling from a supply right now, such as food at a table, or null.</summary>
    public NeedDefinition? NeedInUse =>
        SupplyPosition is { } supply && IsAt(supply) ? RecoveringNeed ?? _leisureNeed : null;

    internal TilePosition RecoveryPosition { get; private set; }

    /// <summary>Where they spend their time while there is nothing to do, or null.</summary>
    internal TilePosition? LeisurePosition { get; set; }

    /// <summary>The supply they are using or on their way to, or null.</summary>
    internal TilePosition? SupplyPosition => RecoveringNeed switch
    {
        { Source: NeedSource.Supplies } => RecoveryPosition,
        null => LeisurePosition,
        _ => null,
    };

    /// <summary>The recovering need's level at the previous step, used to notice a source running out.</summary>
    internal double LastRecoveryLevel { get; set; }

    public bool Overlaps(TileArea area) =>
        IsBodyIn(area, Position) || (NextPosition is { } next && IsBodyIn(area, next));

    public double NeedLevel(string needId) => _needLevels[needId];

    public double NeedCapacity(string needId) => _needCapacities[needId];

    public TaskPriority Priority(string taskTypeId) => _priorities[taskTypeId];

    public void SetPriority(string taskTypeId, TaskPriority priority)
    {
        if (!_priorities.ContainsKey(taskTypeId))
        {
            throw new ArgumentException($"Unknown task type '{taskTypeId}'.", nameof(taskTypeId));
        }

        if (!Enum.IsDefined(priority))
        {
            throw new ArgumentOutOfRangeException(nameof(priority));
        }

        _priorities[taskTypeId] = priority;
    }

    public bool CanUnlock(string skillId)
    {
        var skill = FindSkill(skillId);
        return !_unlockedSkills.Contains(skillId)
            && SkillPoints >= skill.Cost
            && skill.Requires.All(_unlockedSkills.Contains);
    }

    public void Unlock(string skillId)
    {
        if (!CanUnlock(skillId))
        {
            throw new InvalidOperationException($"{Name} cannot unlock '{skillId}' yet.");
        }

        var skill = FindSkill(skillId);
        SkillPoints -= skill.Cost;
        _unlockedSkills.Add(skillId);
        foreach (var (taskType, bonus) in skill.WorkSpeedBonuses)
        {
            _skillSpeeds[taskType] += bonus;
        }

        foreach (var (taskType, bonus) in skill.UnderwaterWorkSpeedBonuses)
        {
            _underwaterBonuses[taskType] += bonus;
        }

        foreach (var (need, bonus) in skill.NeedCapacityBonuses)
        {
            _needCapacities[need] += FullLevel * bonus;
        }

        _abilities.UnionWith(skill.Abilities);
        _seabedSpeedFactor += skill.SeabedSpeedBonus;
    }

    /// <summary>Whether a task is open to them and their skills give them everything it needs.</summary>
    public bool IsQualifiedFor(CrewTask task)
    {
        var typeAbility = _definitions.TaskTypes.First(type => type.Id == task.TypeId).RequiredAbility;
        return (task.OnlyFor is null || task.OnlyFor == this)
            && (typeAbility is null || _abilities.Contains(typeAbility))
            && (task.RequiredAbility is null || _abilities.Contains(task.RequiredAbility));
    }

    public double MoveSpeed(bool underwater) =>
        underwater
            ? _definitions.Settings.SeabedTilesPerSecond * _seabedSpeedFactor
            : _definitions.Settings.WalkTilesPerSecond;

    /// <summary>How well their skills suit a type of work, where 1 is unskilled.</summary>
    public double SkillSpeed(string taskTypeId, bool underwater) =>
        _skillSpeeds[taskTypeId] + (underwater ? _underwaterBonuses[taskTypeId] : 0);

    /// <summary>Work done per second, after the effect of stress.</summary>
    public double WorkSpeed(string taskTypeId, bool underwater) =>
        SkillSpeed(taskTypeId, underwater) * (1 - (_definitions.Settings.WorkSpeedLostAtFullStress * Stress / FullLevel));

    internal void AddExperience(double amount)
    {
        var settings = _definitions.Settings;
        _experience += amount;
        while (_experience >= settings.ExperiencePerSkillPoint && _pointsEarned < settings.MaxSkillPoints)
        {
            _experience -= settings.ExperiencePerSkillPoint;
            _pointsEarned++;
            SkillPoints++;
        }
    }

    internal void StartRecovery(NeedDefinition need, TilePosition source)
    {
        if (RecoveringNeed == need && RecoveryPosition == source)
        {
            return;
        }

        RecoveringNeed = need;
        RecoveryPosition = source;
        LastRecoveryLevel = -1;
    }

    internal void StopRecovery() => RecoveringNeed = null;

    /// <summary>Refills a need where they stand, taking no more from the world than there is room for.</summary>
    internal void Refill(NeedDefinition need, ICrewWorld world, double seconds)
    {
        var wanted = Math.Min(need.RefillPerSecond * seconds, _needCapacities[need.Id] - _needLevels[need.Id]);
        if (wanted > 0)
        {
            _needLevels[need.Id] += world.Take(need.Id, this, wanted);
        }
    }

    internal void AdvanceCondition(ICrewWorld world, double seconds)
    {
        var settings = _definitions.Settings;
        var damage = 0.0;
        var stress = 0.0;
        foreach (var need in _definitions.Needs)
        {
            _needLevels[need.Id] = Math.Max(0, _needLevels[need.Id] - (need.DepletionPerSecond * seconds));
            if (need.Source == NeedSource.Surroundings)
            {
                Refill(need, world, seconds);
            }

            var level = _needLevels[need.Id];
            damage += level <= 0 ? need.DamagePerSecondWhenEmpty : 0;
            stress += level < need.StressfulBelow ? need.StressPerSecond : 0;
        }

        var healthChange = damage > 0 ? -damage : settings.HealthRecoveryPerSecond;
        var stressChange = stress > 0 ? stress : -settings.StressRecoveryPerSecond;
        Health = Math.Clamp(Health + (healthChange * seconds), 0, FullLevel);
        Stress = Math.Clamp(Stress + (stressChange * seconds), 0, FullLevel);
        IsOnStressBreak = Stress >= settings.StressBreakStartsAt
            || (IsOnStressBreak && Stress > settings.StressBreakEndsAt);
    }

    /// <summary>Sets how full a need is when a game starts.</summary>
    internal void SetNeedLevel(string needId, double level) =>
        _needLevels[needId] = Math.Clamp(level, 0, _needCapacities[needId]);

    /// <summary>People are two tiles tall, and their position is where their feet are.</summary>
    private static bool IsBodyIn(TileArea area, TilePosition feet) =>
        area.Contains(feet) || area.Contains(feet with { Y = feet.Y - 1 });

    private bool IsAt(TilePosition position) => NextPosition is null && Position == position;

    private SkillDefinition FindSkill(string skillId) =>
        _definitions.Skills.FirstOrDefault(skill => skill.Id == skillId)
        ?? throw new ArgumentException($"Unknown skill '{skillId}'.", nameof(skillId));
}
