using System;
using Abyssal.Gameplay.Base;
using Abyssal.Player;
using Abyssal.World;
using Godot;

namespace Abyssal.Base;

/// <summary>Lets the player use the fixture nearest to their character, and says what that would do.</summary>
public partial class FixtureControls : Node
{
    private ResearchBase _base = null!;
    private PlayerCharacter _player = null!;

    /// <summary>How close the character's center must be to a fixture to use it, in meters.</summary>
    [Export] public float Reach { get; set; } = 1.2f;

    /// <summary>What the player can do here, or why they cannot. Null when no usable fixture is in reach.</summary>
    public string? Prompt { get; private set; }

    public void Setup(ResearchBase researchBase, PlayerCharacter player)
    {
        _base = researchBase;
        _player = player;
    }

    public override void _PhysicsProcess(double delta)
    {
        var (prompt, action) = FindAction();
        Prompt = action is null ? prompt : $"E   {prompt}";
        if (action is not null && Input.IsActionJustPressed("interact"))
        {
            action();
        }
    }

    private (string? Prompt, Action? Action) FindAction() => FindNearest()?.Definition.Use switch
    {
        FixtureUse.SuitLocker => (
            _player.WearsSuit ? "Take off the diving suit" : "Put on a diving suit",
            () => _player.WearsSuit = !_player.WearsSuit),
        FixtureUse.WaterLock => FindLockAction(_base.WaterLock),
        _ => (null, null),
    };

    private (string? Prompt, Action? Action) FindLockAction(WaterLock waterLock)
    {
        if (waterLock.State is WaterLockState.Filling or WaterLockState.Draining)
        {
            return (waterLock.State == WaterLockState.Filling ? "The lock is flooding" : "The lock is draining", null);
        }

        if (_player.Overlaps(waterLock.InnerHatch) || _player.Overlaps(waterLock.OuterHatch))
        {
            return ("Step clear of the hatch", null);
        }

        if (waterLock.State == WaterLockState.Dry && !_player.WearsSuit && _player.Overlaps(waterLock.Chamber))
        {
            return ("Put on a diving suit before flooding the lock", null);
        }

        var prompt = waterLock.State == WaterLockState.Dry ? "Flood the water lock" : "Drain the water lock";
        return (prompt, () => waterLock.TryCycle());
    }

    private Fixture? FindNearest()
    {
        Fixture? nearest = null;
        var nearestDistance = Reach * WorldScale.PixelsPerTile;
        foreach (var fixture in _base.Fixtures)
        {
            if (fixture.Definition.Use == FixtureUse.None)
            {
                continue;
            }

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
}
