using Abyssal.Characters;
using Abyssal.Gameplay.Base;
using Abyssal.Gameplay.Player;
using Abyssal.Simulation.World;
using Abyssal.World;
using Godot;

namespace Abyssal.Player;

/// <summary>
/// The player's character. It walks, jumps and climbs ladders, and the camera follows it. In water it
/// sinks and walks the seabed, slower and with floatier jumps than in air.
/// </summary>
public partial class PlayerCharacter : CharacterBody2D, IPerson
{
    /// <summary>Top speed on foot, in meters per second.</summary>
    [Export] public float WalkSpeed { get; set; } = 5;

    /// <summary>Speed on a ladder, in meters per second.</summary>
    [Export] public float ClimbSpeed { get; set; } = 3.5f;

    /// <summary>Upward speed at the start of a jump, in meters per second. The default clears one tile.</summary>
    [Export] public float JumpSpeed { get; set; } = 6.4f;

    /// <summary>Fall acceleration in air, in meters per second, each second.</summary>
    [Export] public float Gravity { get; set; } = 15;

    /// <summary>Top speed on foot in water, in meters per second.</summary>
    [Export] public float SeabedSpeed { get; set; } = 2.6f;

    /// <summary>Upward speed at the start of a jump in water, in meters per second. The default clears two tiles.</summary>
    [Export] public float SeabedJumpSpeed { get; set; } = 4.3f;

    /// <summary>Fall acceleration in water, in meters per second, each second.</summary>
    [Export] public float SinkGravity { get; set; } = 4;

    /// <summary>Fastest fall in water, in meters per second.</summary>
    [Export] public float SinkSpeed { get; set; } = 2.5f;

    /// <summary>Change of walking speed in water, in meters per second, each second.</summary>
    [Export] public float SeabedAcceleration { get; set; } = 6;

    /// <summary>Change of walking speed in air, in meters per second, each second.</summary>
    [Export] public float Acceleration { get; set; } = 30;

    [Export] public float MinZoom { get; set; } = 0.5f;
    [Export] public float MaxZoom { get; set; } = 2;
    [Export] public float ZoomStep { get; set; } = 1.1f;

    // Below this speed, in meters per second, the character stands.
    private const float SlowestStep = 0.2f;

    // Breath or health, from 0 to 100, below which the character looks worried.
    private const double WorryBelow = 50;

    // Falling faster than this, in meters per second, shows on the face.
    private const float StartlingFall = 3;

    // Height of the eyes above the middle of the character, in pixels.
    private const float EyeHeight = 20;

    private Camera2D _camera = null!;
    private CollisionShape2D _shape = null!;
    private CharacterRig _rig = null!;
    private TileWorld _world = null!;
    private ResearchBase _base = null!;
    private bool _isSitting;

    /// <summary>The character's condition and belongings.</summary>
    public PlayerState State { get; private set; } = null!;

    public override void _Ready()
    {
        _camera = GetNode<Camera2D>("Camera");
        _shape = GetNode<CollisionShape2D>("Shape");
        _rig = GetNode<CharacterRig>("Rig");
    }

    /// <summary>Puts the character in a world, standing where the base has new players start.</summary>
    public void Setup(TileWorld world, ResearchBase researchBase, PlayerState state)
    {
        _world = world;
        _base = researchBase;
        State = state;
        State.Collapsed += ReturnToStart;
        LimitCameraTo(world.Width, world.Height);
        ReturnToStart();
    }

    /// <summary>Sits down in the middle of a seat, until the player moves.</summary>
    public void SitOn(TileArea seat)
    {
        _isSitting = true;
        StandOn(WorldScale.RectOf(seat));
    }

    public bool WearsSuit => State.WearsSuit;

    /// <summary>Whether the character is in the water outside the base.</summary>
    public bool IsInOpenWater => !_base.IsInside(Tile) && !_world[Tile].IsDry(_world.Materials);

    /// <summary>Where the character looks from, in world pixels.</summary>
    public Vector2 Eyes => GlobalPosition + Vector2.Up * EyeHeight;

    public TilePosition Tile => WorldScale.TileAt(GlobalPosition);

    public bool Overlaps(TilePosition tile) => Overlaps(new TileArea(tile.X, tile.Y, 1, 1));

    public bool Overlaps(TileArea area) =>
        (_shape.GlobalTransform * _shape.Shape.GetRect()).Intersects(WorldScale.RectOf(area));

    public override void _PhysicsProcess(double delta)
    {
        var direction = Input.GetVector("move_left", "move_right", "move_up", "move_down");
        State.Advance(Tile, delta);
        _isSitting &= direction == Vector2.Zero;
        _rig.WearSuit(State.WearsSuit);
        _rig.IsSubmerged = !_world[Tile].IsDry(_world.Materials);
        _rig.Feel(Feeling());
        if (_isSitting)
        {
            _rig.Show(CharacterPose.Sit);
            return;
        }

        Move(direction, (float)delta);
        _rig.Face(direction.X);
        MoveAndSlide();
        StayInsideTheWorld();
        ShowMovement();
    }

    public override void _UnhandledInput(InputEvent @event)
    {
        if (@event.IsActionPressed("zoom_in"))
        {
            Zoom(ZoomStep);
        }
        else if (@event.IsActionPressed("zoom_out"))
        {
            Zoom(1 / ZoomStep);
        }
    }

    /// <summary>Stops the camera at the edges of a world with the given size in tiles.</summary>
    private void LimitCameraTo(int width, int height)
    {
        _camera.LimitLeft = 0;
        _camera.LimitTop = 0;
        _camera.LimitRight = width * WorldScale.PixelsPerTile;
        _camera.LimitBottom = height * WorldScale.PixelsPerTile;
    }

    private void ReturnToStart()
    {
        _isSitting = false;
        StandOn(WorldScale.RectOf(_base.PlayerStart));
    }

    private void StandOn(Rect2 area)
    {
        Velocity = Vector2.Zero;
        Position = new Vector2(area.GetCenter().X, area.End.Y - _shape.Shape.GetRect().Size.Y / 2);
    }

    private FaceExpression Feeling() =>
        State.Breath < WorryBelow || State.Health < WorryBelow ? FaceExpression.Stressed
        : _isSitting ? FaceExpression.Happy
        : MotionMode == MotionModeEnum.Grounded && Velocity.Y > StartlingFall * WorldScale.PixelsPerTile ? FaceExpression.Surprised
        : FaceExpression.Calm;

    /// <summary>Shows the movement that actually happened, so walking into a wall looks like standing.</summary>
    private void ShowMovement()
    {
        var velocity = Velocity / WorldScale.PixelsPerTile;
        if (IsOnFloor() && Mathf.Abs(velocity.X) > SlowestStep)
        {
            _rig.Walk(Mathf.Abs(velocity.X));
        }
        else if (IsOnFloor())
        {
            _rig.Show(CharacterPose.Stand);
        }
        else if (_base.IsClimbable(Tile))
        {
            _rig.Show(CharacterPose.Climb, Mathf.Abs(velocity.Y) / ClimbSpeed);
        }
        else
        {
            _rig.Show(CharacterPose.Fall);
        }
    }

    private void Move(Vector2 direction, float seconds)
    {
        var isInWater = !_world[Tile].IsDry(_world.Materials);
        var (walkSpeed, acceleration) = isInWater ? (SeabedSpeed, SeabedAcceleration) : (WalkSpeed, Acceleration);
        var velocity = Velocity / WorldScale.PixelsPerTile;
        velocity.X = Mathf.MoveToward(velocity.X, direction.X * walkSpeed, acceleration * seconds);
        if (_base.IsClimbable(Tile))
        {
            velocity.Y = direction.Y * ClimbSpeed;
            if (direction is { X: 0, Y: not 0 })
            {
                // Lines the character up with the ladder, so that it fits through the opening in the floor.
                var offset = (WorldScale.CenterOf(Tile).X - GlobalPosition.X) / WorldScale.PixelsPerTile;
                velocity.X = Mathf.Clamp(offset / seconds, -WalkSpeed, WalkSpeed);
            }
        }
        else if (IsOnFloor() && Input.IsActionPressed("move_up"))
        {
            velocity.Y = isInWater ? -SeabedJumpSpeed : -JumpSpeed;
        }
        else if (isInWater)
        {
            velocity.Y = Mathf.MoveToward(velocity.Y, SinkSpeed, SinkGravity * seconds);
        }
        else
        {
            velocity.Y += Gravity * seconds;
        }

        Velocity = velocity * WorldScale.PixelsPerTile;
    }

    private void Zoom(float factor) =>
        _camera.Zoom = Vector2.One * Mathf.Clamp(_camera.Zoom.X * factor, MinZoom, MaxZoom);

    private void StayInsideTheWorld()
    {
        var half = _shape.Shape.GetRect().Size / 2;
        GlobalPosition = GlobalPosition.Clamp(
            half,
            new Vector2(_camera.LimitRight, _camera.LimitBottom) - half);
    }
}
