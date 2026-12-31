using System;
using System.Collections.Generic;
using System.Linq;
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
public sealed class CrewMember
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
    private double _swimSpeedFactor = 1;
    private double _experience;
    private int _pointsEarned;

    internal CrewMember(int id, string name, TilePosition position, CrewDefinitions definitions)
    {
        Id = id;
        Name = name;
        Position = position;
        _definitions = definitions;
        _needLevels = definitions.Needs.ToDictionary(need => need.Id, _ => FullLevel);
        _needCapacities = definitions.Needs.ToDictionary(need => need.Id, _ => FullLevel);
        _priorities = definitions.TaskTypes.ToDictionary(type => type.Id, _ => TaskPriority.Normal);
        _skillSpeeds = definitions.TaskTypes.ToDictionary(type => type.Id, _ => 1.0);
        _underwaterBonuses = definitions.TaskTypes.ToDictionary(type => type.Id, _ => 0.0);
        _pointsEarned = definitions.Settings.StartingSkillPoints;
        SkillPoints = _pointsEarned;
    }

    public int Id { get; }

    public string Name { get; }

    public TilePosition Position { get; internal set; }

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

    internal TilePosition RecoveryPosition { get; private set; }

    /// <summary>The recovering need's level at the previous step, used to notice a source running out.</summary>
    internal double LastRecoveryLevel { get; set; }

    /// <summary>Fraction of the next step already walked.</summary>
    internal double StepProgress { get; set; }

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
        _swimSpeedFactor += skill.SwimSpeedBonus;
    }

    /// <summary>Whether their skills give them everything a task needs.</summary>
    public bool IsQualifiedFor(CrewTask task)
    {
        var typeAbility = _definitions.TaskTypes.First(type => type.Id == task.TypeId).RequiredAbility;
        return (typeAbility is null || _abilities.Contains(typeAbility))
            && (task.RequiredAbility is null || _abilities.Contains(task.RequiredAbility));
    }

    public double MoveSpeed(bool underwater) =>
        underwater
            ? _definitions.Settings.SwimTilesPerSecond * _swimSpeedFactor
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
        StepProgress = 0;
    }

    internal void StopRecovery()
    {
        RecoveringNeed = null;
        StepProgress = 0;
    }

    /// <summary>Refills a need where they stand, taking no more from the world than there is room for.</summary>
    internal void Refill(NeedDefinition need, ICrewWorld world, double seconds)
    {
        var wanted = Math.Min(need.RefillPerSecond * seconds, _needCapacities[need.Id] - _needLevels[need.Id]);
        if (wanted > 0)
        {
            _needLevels[need.Id] += world.Take(need.Id, Position, wanted);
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

    private SkillDefinition FindSkill(string skillId) =>
        _definitions.Skills.FirstOrDefault(skill => skill.Id == skillId)
        ?? throw new ArgumentException($"Unknown skill '{skillId}'.", nameof(skillId));
}
