using System;
using System.Collections.Generic;
using System.Linq;
using Abyssal.Gameplay.Base;
using Abyssal.Player;
using Abyssal.World;
using Godot;

namespace Abyssal.Base;

/// <summary>
/// Lets the player use and maintain the fixture nearest to their character, and says how it is doing
/// and what they can do with it.
/// </summary>
public partial class FixtureControls : Node
{
    // Better than this, maintenance is not worth offering.
    private const double WornCondition = 0.95;

    private Fixture[] _usable = [];
    private ResearchBase _base = null!;
    private LockOperator _lock = null!;
    private PlayerCharacter _player = null!;

    /// <summary>How close the character's center must be to a fixture to use it, in meters.</summary>
    [Export] public float Reach { get; set; } = 1.2f;

    /// <summary>The state of the fixture in reach and what can be done with it, or null when there is none.</summary>
    public string? Prompt { get; private set; }

    public void Setup(ResearchBase researchBase, LockOperator lockOperator, PlayerCharacter player)
    {
        _base = researchBase;
        _lock = lockOperator;
        _player = player;
        _usable = researchBase.Fixtures.Where(IsUsable).ToArray();
    }

    public override void _PhysicsProcess(double delta)
    {
        if (FindNearest() is not { } fixture)
        {
            Prompt = null;
            return;
        }

        var lines = new List<string>();
        if (Describe(fixture) is { } state)
        {
            lines.Add(state);
        }

        if (FindUse(fixture, delta) is { } use)
        {
            lines.Add(use.Perform is null ? use.Text : $"{(use.IsHeld ? "Hold E" : "E")}   {use.Text}");
            if (use.Perform is not null && IsPressed("interact", use.IsHeld))
            {
                use.Perform();
            }
        }

        if (fixture.Upkeep is { Condition: < WornCondition } upkeep)
        {
            lines.Add("Hold R   Maintain");
            if (IsPressed("maintain", isHeld: true))
            {
                upkeep.Maintain(delta);
            }
        }

        Prompt = string.Join('\n', lines);
    }

    private static bool IsUsable(Fixture fixture) =>
        fixture.Definition.Use != FixtureUse.None
        || fixture.Upkeep is not null
        || fixture.PlantPot is not null
        || fixture.Definition.SuitRefill is not null;

    private static bool IsPressed(StringName action, bool isHeld) =>
        isHeld ? Input.IsActionPressed(action) : Input.IsActionJustPressed(action);

    private static string? Describe(Fixture fixture)
    {
        var name = fixture.Definition.Name;
        if (fixture.PlantPot is { } pot)
        {
            return $"{name}   {(pot.IsGrown ? "ready to harvest" : $"{pot.Growth:0%} grown")}";
        }

        if (fixture.Upkeep is not { } upkeep)
        {
            return null;
        }

        var state = fixture.State == MachineState.Broken ? "broken"
            : fixture.Reactor is { } reactor ? $"{reactor.FuelKilograms:0.0} kg of fuel"
            : fixture.Battery is { } battery ? $"{battery.Kilojoules / battery.Capacity:0%} charged"
            : fixture.State switch
            {
                MachineState.Off => "no power",
                MachineState.Operating => "making oxygen",
                _ => "ready",
            };
        return $"{name}   {state}   condition {upkeep.Condition:0%}";
    }

    private FixtureAction? FindUse(Fixture fixture, double delta)
    {
        var player = _player.State;
        if (fixture.Reactor is { } reactor)
        {
            return player.OrganicMaterialKilograms > 0
                ? new($"Add organic material ({player.OrganicMaterialKilograms:0.#} kg)", () => player.Refuel(reactor))
                : new("Bring plants or fish to fuel it");
        }

        if (fixture.PlantPot is { IsGrown: true } pot)
        {
            return player.HasRoomFor(pot.HarvestKilograms)
                ? new($"Harvest {pot.HarvestKilograms:0.#} kg", () => player.Harvest(pot))
                : new("You cannot carry any more");
        }

        if (fixture.Definition.SuitRefill is { } refill)
        {
            return !player.WearsSuit || player.SuitOxygenShare >= 1 ? new("Your suit's tank is full")
                : _base.Power.Kilojoules <= 0 ? new("The base has no power")
                : new("Refill your suit", () => player.RefillSuit(refill, delta), IsHeld: true);
        }

        return fixture.Definition.Use switch
        {
            FixtureUse.SuitLocker => player.WearsSuit
                ? new("Take off the diving suit", player.TakeOffSuit)
                : new("Put on a diving suit", player.PutOnSuit),
            FixtureUse.WaterLock => FindLockUse(_base.WaterLock),
            FixtureUse.Seat => player.WearsSuit
                ? new("Take off the diving suit to sit down")
                : new("Sit down", () => _player.SitOn(fixture.Area)),
            _ => null,
        };
    }

    private FixtureAction FindLockUse(WaterLock waterLock)
    {
        if (waterLock.State is WaterLockState.Filling or WaterLockState.Draining)
        {
            return new(waterLock.State == WaterLockState.Filling ? "The lock is flooding" : "The lock is draining");
        }

        if (_player.Overlaps(waterLock.InnerHatch) || _player.Overlaps(waterLock.OuterHatch))
        {
            return new("Step clear of the hatch");
        }

        if (waterLock.State == WaterLockState.Dry && !_player.State.WearsSuit && _player.Overlaps(waterLock.Chamber))
        {
            return new("Put on a diving suit before flooding the lock");
        }

        if (!_lock.IsSafeToCycle)
        {
            return new("Wait until the crew are clear of the lock");
        }

        var text = waterLock.State == WaterLockState.Dry ? "Flood the water lock" : "Drain the water lock";
        return new(text, () => waterLock.TryCycle());
    }

    private Fixture? FindNearest()
    {
        Fixture? nearest = null;
        var nearestDistance = Reach * WorldScale.PixelsPerTile;
        foreach (var fixture in _usable)
        {
            var area = WorldScale.RectOf(fixture.Area);
            var distance = _player.GlobalPosition.DistanceTo(_player.GlobalPosition.Clamp(area.Position, area.End));
            if (distance < nearestDistance)
            {
                nearest = fixture;
                nearestDistance = distance;
            }
        }

        return nearest;
    }

    /// <summary>What E does, or, without anything to perform, why it does nothing.</summary>
    private sealed record FixtureAction(string Text, Action? Perform = null, bool IsHeld = false);
}
