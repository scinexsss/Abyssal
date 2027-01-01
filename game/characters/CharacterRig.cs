using System;
using Abyssal.Lighting;
using Godot;

namespace Abyssal.Characters;

/// <summary>What a character is doing with its body. Each one has an animation of the same name in the rig.</summary>
public enum CharacterPose
{
    Stand,
    Walk,
    Fall,
    Climb,
    Swim,
    Sit,
    Sleep,
    Work,

    /// <summary>Dead on the ground.</summary>
    Lie,
}

/// <summary>
/// A jointed character drawn from the body parts in <c>characters/&lt;outfit&gt;</c>. Everyone in the
/// colony can share it: whoever controls the character says what it does, and the rig only shows it.
/// Its origin is at the character's feet, and it faces right until it is turned.
/// </summary>
public partial class CharacterRig : Node2D
{
    private const string Uniform = "uniform";
    private const string Suit = "suit";
    private const double BlendSeconds = 0.18;

    // How far the body tips toward where it swims, and how fast it does so.
    private static readonly float SwimLean = Mathf.DegToRad(62);
    private const float LeanSpeed = 4;

    private AnimationPlayer _animation = null!;
    private Node2D _lean = null!;
    private Node2D _suitLights = null!;
    private CpuParticles2D _bubbles = null!;
    private Sprite2D[] _parts = [];
    private CharacterPose _pose;
    private bool? _wearsSuit;
    private float _targetLean;

    public override void _Ready()
    {
        _animation = GetNode<AnimationPlayer>("Animation");
        _lean = GetNode<Node2D>("Lean");
        _suitLights = GetNode<Node2D>("%SuitLights");
        _bubbles = GetNode<CpuParticles2D>("%Bubbles");
        _parts = Array.ConvertAll([.. FindChildren("Picture*", nameof(Sprite2D))], part => (Sprite2D)part);
        _animation.Play(nameof(CharacterPose.Stand));
        WearSuit(false);
    }

    /// <summary>Changes between work clothes and a diving suit.</summary>
    public void WearSuit(bool wearsSuit)
    {
        if (wearsSuit == _wearsSuit)
        {
            return;
        }

        _wearsSuit = wearsSuit;
        _suitLights.Visible = wearsSuit;
        foreach (var part in _parts)
        {
            var name = part.GetMeta("part").AsString();
            part.Texture = LitTexture.Load($"res://characters/{(wearsSuit ? Suit : Uniform)}/{name}");
        }
    }

    /// <summary>Turns the character to the left or right. Zero leaves it as it is.</summary>
    public void Face(float direction)
    {
        if (direction != 0)
        {
            Scale = new Vector2(Mathf.Sign(direction), 1);
        }
    }

    /// <param name="pose">The movement to show.</param>
    /// <param name="pace">Speed of the movement, where 1 is as animated and 0 holds still.</param>
    public void Show(CharacterPose pose, float pace = 1)
    {
        if (pose != _pose)
        {
            _pose = pose;
            _animation.Play(pose.ToString(), BlendSeconds);
        }

        _animation.SpeedScale = pace;
        _bubbles.Emitting = pose == CharacterPose.Swim;
        if (pose != CharacterPose.Swim)
        {
            _targetLean = 0;
        }
    }

    /// <summary>Shows swimming in a direction, where the length is the share of full speed.</summary>
    public void Swim(Vector2 direction)
    {
        Show(CharacterPose.Swim, 0.35f + 0.9f * direction.Length());

        // Upright when treading water or rising, and flat or head down when moving along or down.
        _targetLean = SwimLean * (Mathf.Abs(direction.X) + 1.6f * Mathf.Max(0, direction.Y));
    }

    public override void _Process(double delta) =>
        _lean.Rotation = Mathf.Lerp(_lean.Rotation, _targetLean, 1 - Mathf.Exp(-LeanSpeed * (float)delta));
}
