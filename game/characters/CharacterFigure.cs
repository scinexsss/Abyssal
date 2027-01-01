using System;
using System.Linq;
using Abyssal.Lighting;
using Godot;

namespace Abyssal.Characters;

/// <summary>
/// The pictures, joints and animations of a person in one kind of clothing. The uniform and the much bulkier
/// diving suit each have a scene with this script, because their joints are in different places and the same
/// pose moves differently in them. Both have the same animations, one for each <see cref="CharacterPose"/>.
/// </summary>
/// <remarks>
/// The joints under <c>Lean/Body</c> are animated, and each <see cref="BentSprite"/> follows some of them.
/// Its <c>layer</c> metadata names the part of the look and the picture it shows.
/// </remarks>
public partial class CharacterFigure : Node2D
{
    private const double BlendSeconds = 0.22;
    private const float LeanSpeed = 4;

    private AnimationPlayer _animation = null!;
    private Node2D _lean = null!;
    private Sprite2D _skull = null!;
    private CharacterFace _face = null!;
    private Sprite2D _hair = null!;
    private CpuParticles2D? _bubbles;
    private CpuParticles2D? _sediment;
    private BentSprite[] _layers = [];
    private CharacterPose _pose;

    /// <summary>Speed in meters per second at which the walk was animated.</summary>
    [Export] public float WalkSpeed { get; set; } = 1;

    /// <summary>Speed in meters per second at which the run was animated.</summary>
    [Export] public float RunSpeed { get; set; } = 1;

    /// <summary>The folder in <c>characters/outfits</c> to show, or nothing to show the person's own outfit.</summary>
    [Export] public string FixedOutfit { get; set; } = "";

    /// <summary>How far the body tips forward, in radians.</summary>
    public float TargetLean { get; set; }

    /// <summary>Whether the figure is under water, where its steps stir up the ground.</summary>
    public bool IsSubmerged { get; set; }

    public override void _Ready()
    {
        _animation = GetNode<AnimationPlayer>("Animation");
        _lean = GetNode<Node2D>("Lean");
        _skull = GetNode<Sprite2D>("%Skull");
        _face = GetNode<CharacterFace>("%Face");
        _hair = GetNode<Sprite2D>("%Hair");
        _bubbles = GetNodeOrNull<CpuParticles2D>("%Bubbles");
        _sediment = GetNodeOrNull<CpuParticles2D>("%Sediment");
        _layers = [.. _lean.GetChildren().OfType<BentSprite>()];
        _animation.Play(nameof(CharacterPose.Stand));
    }

    public void Wear(CharacterLook look)
    {
        _skull.Texture = LitTexture.Load($"res://characters/people/{look.Body}/head");
        _face.Load(look.Body);
        _hair.Texture = LitTexture.Load($"res://characters/people/{look.Hair}/hair");
        foreach (var layer in _layers)
        {
            var (part, picture) = layer.GetMeta("layer").AsString().Split('/') is [var first, var second]
                ? (first, second)
                : throw new InvalidOperationException($"The layer metadata of {layer.Name} must read part/picture.");
            var folder = part == "body" ? $"people/{look.Body}"
                : $"outfits/{(FixedOutfit.Length > 0 ? FixedOutfit : look.Outfit)}";
            layer.Picture = LitTexture.Load($"res://characters/{folder}/{picture}");
        }
    }

    public void Feel(FaceExpression expression) => _face.Show(expression);

    /// <param name="pose">The movement to show.</param>
    /// <param name="pace">Speed of the movement, where 1 is as animated and 0 holds still.</param>
    public void Show(CharacterPose pose, float pace)
    {
        if (pose != _pose)
        {
            _pose = pose;
            _animation.Play(pose.ToString(), BlendSeconds);
        }

        _animation.SpeedScale = pace;
    }

    public override void _Process(double delta)
    {
        _lean.Rotation = Mathf.Lerp(_lean.Rotation, TargetLean, 1 - Mathf.Exp(-LeanSpeed * (float)delta));
        if (_bubbles is not null && _sediment is not null)
        {
            _bubbles.Emitting = IsSubmerged && Visible;
            _sediment.Emitting = IsSubmerged && Visible && _pose is CharacterPose.Walk or CharacterPose.Run or CharacterPose.Trudge;
        }
    }
}
