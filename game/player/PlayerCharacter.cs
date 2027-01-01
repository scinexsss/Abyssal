using Abyssal.Simulation.World;
using Abyssal.World;
using Godot;

namespace Abyssal.Player;

/// <summary>A stand-in for the player's character. It swims in every direction and the camera follows it.</summary>
public partial class PlayerCharacter : CharacterBody2D
{
    /// <summary>Top speed in meters per second.</summary>
    [Export] public float Speed { get; set; } = 7;

    /// <summary>Change of speed in meters per second, each second.</summary>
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

    public override void _Ready()
    {
        _camera = GetNode<Camera2D>("Camera");
        _shape = GetNode<CollisionShape2D>("Shape");
    }

    public TilePosition Tile => WorldScale.TileAt(GlobalPosition);

    public Vector2 LampPosition => GlobalPosition + LampOffset;

    /// <summary>Stops the camera at the edges of a world with the given size in tiles.</summary>
    public void LimitCameraTo(int width, int height)
    {
        _camera.LimitLeft = 0;
        _camera.LimitTop = 0;
        _camera.LimitRight = width * WorldScale.PixelsPerTile;
        _camera.LimitBottom = height * WorldScale.PixelsPerTile;
    }

    public bool Overlaps(TilePosition tile) =>
        (_shape.GlobalTransform * _shape.Shape.GetRect()).Intersects(WorldScale.RectOf(tile));

    public override void _PhysicsProcess(double delta)
    {
        var direction = Input.GetVector("move_left", "move_right", "move_up", "move_down");
        Velocity = Velocity.MoveToward(
            direction * Speed * WorldScale.PixelsPerTile,
            Acceleration * WorldScale.PixelsPerTile * (float)delta);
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
