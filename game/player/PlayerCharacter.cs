using Abyssal.Gameplay.Base;
using Abyssal.Gameplay.Player;
using Abyssal.Simulation.World;
using Abyssal.World;
using Godot;

namespace Abyssal.Player;

/// <summary>
/// The player's character. It walks, jumps and climbs ladders in air, swims in every direction in
/// water, and the camera follows it.
/// </summary>
public partial class PlayerCharacter : CharacterBody2D
{
    /// <summary>Top speed in water, in meters per second.</summary>
    [Export] public float SwimSpeed { get; set; } = 7;

    /// <summary>Top speed on foot, in meters per second.</summary>
    [Export] public float WalkSpeed { get; set; } = 5;

    /// <summary>Speed on a ladder, in meters per second.</summary>
    [Export] public float ClimbSpeed { get; set; } = 3.5f;

    /// <summary>Upward speed at the start of a jump, in meters per second. The default clears one tile.</summary>
    [Export] public float JumpSpeed { get; set; } = 6.4f;

    /// <summary>Fall acceleration in air, in meters per second, each second.</summary>
    [Export] public float Gravity { get; set; } = 15;

    /// <summary>Change of walking or swimming speed in meters per second, each second.</summary>
    [Export] public float Acceleration { get; set; } = 30;

    [Export] public float MinZoom { get; set; } = 0.5f;
    [Export] public float MaxZoom { get; set; } = 2;
    [Export] public float ZoomStep { get; set; } = 1.1f;

    /// <summary>Color of the light from the helmet.</summary>
    [Export] public Color LampColor { get; set; } = new(1, 0.86f, 0.68f);

    /// <summary>Position of the helmet's lamp, in pixels from the character's center.</summary>
    [Export] public Vector2 LampOffset { get; set; } = new(0, -20);

    private Camera2D _camera = null!;
    private CollisionShape2D _shape = null!;
    private Node2D _pictures = null!;
    private CanvasItem _suit = null!;
    private CanvasItem _uniform = null!;
    private CanvasItem _uniformSitting = null!;
    private TileWorld _world = null!;
    private ResearchBase _base = null!;
    private bool _isSitting;

    /// <summary>The character's condition and belongings.</summary>
    public PlayerState State { get; private set; } = null!;

    public override void _Ready()
    {
        _camera = GetNode<Camera2D>("Camera");
        _shape = GetNode<CollisionShape2D>("Shape");
        _pictures = GetNode<Node2D>("Pictures");
        _suit = GetNode<CanvasItem>("Pictures/Suit");
        _uniform = GetNode<CanvasItem>("Pictures/Uniform");
        _uniformSitting = GetNode<CanvasItem>("Pictures/UniformSitting");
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

    public TilePosition Tile => WorldScale.TileAt(GlobalPosition);

    public Vector2 LampPosition => GlobalPosition + LampOffset;

    public bool Overlaps(TilePosition tile) => Overlaps(new TileArea(tile.X, tile.Y, 1, 1));

    public bool Overlaps(TileArea area) =>
        (_shape.GlobalTransform * _shape.Shape.GetRect()).Intersects(WorldScale.RectOf(area));

    public override void _PhysicsProcess(double delta)
    {
        var direction = Input.GetVector("move_left", "move_right", "move_up", "move_down");
        State.Advance(Tile, delta);
        _isSitting &= direction == Vector2.Zero;
        ShowPicture();
        if (_isSitting)
        {
            return;
        }

        if (_world[Tile].IsDry(_world.Materials))
        {
            MoveInAir(direction, (float)delta);
        }
        else
        {
            Swim(direction, (float)delta);
        }

        if (direction.X != 0)
        {
            _pictures.Scale = new Vector2(Mathf.Sign(direction.X), 1);
        }

        MoveAndSlide();
        StayInsideTheWorld();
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

    private void ShowPicture()
    {
        _suit.Visible = State.WearsSuit;
        _uniform.Visible = !State.WearsSuit && !_isSitting;
        _uniformSitting.Visible = !State.WearsSuit && _isSitting;
    }

    private void Swim(Vector2 direction, float seconds)
    {
        MotionMode = MotionModeEnum.Floating;
        Velocity = Velocity.MoveToward(
            direction * SwimSpeed * WorldScale.PixelsPerTile,
            Acceleration * WorldScale.PixelsPerTile * seconds);
    }

    private void MoveInAir(Vector2 direction, float seconds)
    {
        MotionMode = MotionModeEnum.Grounded;
        var velocity = Velocity / WorldScale.PixelsPerTile;
        velocity.X = Mathf.MoveToward(velocity.X, direction.X * WalkSpeed, Acceleration * seconds);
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
            velocity.Y = -JumpSpeed;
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
