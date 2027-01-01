using Abyssal.Characters;
using Abyssal.Gameplay.Base;
using Abyssal.Gameplay.Crew;
using Abyssal.Simulation.World;
using Abyssal.World;
using Godot;

namespace Abyssal.Crew;

/// <summary>
/// Shows one crew member. The simulation moves them from tile to tile, and this shows them in between.
/// Its origin is at their feet.
/// </summary>
public partial class CrewMemberView : Node2D
{
    private CharacterRig _rig = null!;
    private CrewMember _member = null!;
    private TileWorld _world = null!;
    private ResearchBase _base = null!;

    /// <summary>Speed, in meters per second, at which the rig's walking and climbing look right.</summary>
    [Export] public float AnimatedSpeed { get; set; } = 4;

    /// <summary>Speed, in meters per second, that looks like swimming with full strength.</summary>
    [Export] public float FullSwimSpeed { get; set; } = 2.5f;

    public void Setup(CrewMember member, TileWorld world, ResearchBase researchBase)
    {
        _member = member;
        _world = world;
        _base = researchBase;
        _rig = GetNode<CharacterRig>("Rig");
        GetNode<Label>("Name").Text = member.Name;
        Position = FeetPosition();
    }

    public override void _PhysicsProcess(double delta)
    {
        var position = FeetPosition();
        var velocity = (position - Position) / WorldScale.PixelsPerTile / (float)delta;
        Position = position;
        _rig.WearSuit(_member.WearsSuit);
        _rig.Face(velocity.X);
        ShowPose(velocity);
    }

    private void ShowPose(Vector2 velocity)
    {
        var fixture = _base.FixtureAt(_member.Position);
        if (!_member.IsAlive)
        {
            _rig.Show(CharacterPose.Lie, pace: 0);
        }
        else if (_member.NeedInUse is not null && fixture?.Definition.CrewSupply is { IsPersonal: true })
        {
            // Every bed has its pillow on the left.
            _rig.Face(1);
            _rig.Show(CharacterPose.Sleep);
        }
        else if (_member.NeedInUse is not null && fixture?.Definition.Use == FixtureUse.Seat)
        {
            _rig.Show(CharacterPose.Sit);
        }
        else if (_member.IsWorking)
        {
            _rig.Show(CharacterPose.Work);
        }
        else if (!_world[_member.Position].IsDry(_world.Materials))
        {
            _rig.Swim(velocity / FullSwimSpeed);
        }
        else if (velocity == Vector2.Zero)
        {
            _rig.Show(CharacterPose.Stand);
        }
        else
        {
            _rig.Show(velocity.X == 0 ? CharacterPose.Climb : CharacterPose.Walk, velocity.Length() / AnimatedSpeed);
        }
    }

    private Vector2 FeetPosition()
    {
        var feet = FeetAt(_member.Position);
        return _member.NextPosition is { } next ? feet.Lerp(FeetAt(next), (float)_member.StepProgress) : feet;
    }

    private static Vector2 FeetAt(TilePosition tile)
    {
        var area = WorldScale.RectOf(tile);
        return new Vector2(area.GetCenter().X, area.End.Y);
    }
}
