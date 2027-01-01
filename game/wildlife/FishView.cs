using Abyssal.Gameplay.Wildlife;
using Abyssal.World;
using Godot;

namespace Abyssal.Wildlife;

/// <summary>The picture of one fish, which faces right in its scene. Its origin is the fish's middle.</summary>
public partial class FishView : Node2D
{
    // How narrow the tail gets when it points toward or away from the viewer.
    private const float NarrowestTail = 0.45f;

    // Slower than this, in meters per second, a fish keeps facing the way it did.
    private const float SlowestTurn = 0.15f;

    private Fish _fish = null!;
    private float _facing = 1;
    private float _beat;

    /// <summary>The tail fin, whose origin is where it joins the body.</summary>
    [Export] public Node2D Tail { get; set; } = null!;

    /// <summary>Tail beats per meter.</summary>
    [Export] public float BeatsPerMeter { get; set; } = 1.2f;

    /// <summary>How long it takes to turn around, in seconds.</summary>
    [Export] public float TurnSeconds { get; set; } = 0.25f;

    /// <summary>The most it points up or down, in degrees.</summary>
    [Export] public float SteepestTilt { get; set; } = 25;

    public void Show(Fish fish)
    {
        _fish = fish;
        _facing = fish.Velocity.X < 0 ? -1 : 1;
        Move();
    }

    public override void _Process(double delta)
    {
        Move();
        var speed = _fish.Velocity.Length();
        _beat += speed * BeatsPerMeter * Mathf.Tau * (float)delta;
        Tail.Scale = new Vector2(Mathf.Lerp(NarrowestTail, 1, (Mathf.Cos(_beat) + 1) / 2), 1);

        var side = Mathf.Abs(_fish.Velocity.X) < SlowestTurn ? Mathf.Sign(_facing) : Mathf.Sign(_fish.Velocity.X);
        _facing = Mathf.MoveToward(_facing, side, 2 * (float)delta / TurnSeconds);

        // Turning squeezes the picture, as if the fish swung around. It never gets so thin that it vanishes.
        var width = Mathf.Max(Mathf.Abs(_facing), 0.35f);
        Scale = new Vector2(_facing < 0 ? -width : width, 1);
        var tilt = Mathf.Atan2(_fish.Velocity.Y, Mathf.Max(Mathf.Abs(_fish.Velocity.X), 0.5f));
        var steepest = Mathf.DegToRad(SteepestTilt);
        Rotation = Mathf.Clamp(tilt, -steepest, steepest) * _facing;
    }

    /// <summary>Carries the movement on between two simulation steps, so that it is smooth at any frame rate.</summary>
    private void Move()
    {
        var ahead = (float)(Engine.GetPhysicsInterpolationFraction() / Engine.PhysicsTicksPerSecond);
        var position = _fish.Position + _fish.Velocity * ahead;
        Position = new Vector2(position.X, position.Y) * WorldScale.PixelsPerTile;
    }
}
