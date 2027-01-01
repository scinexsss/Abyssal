using System;
using System.Linq;
using Abyssal.Lighting;
using Godot;

namespace Abyssal.Characters;

/// <summary>What a character is doing with its body. Each one has an animation of the same name in the rig.</summary>
public enum CharacterPose
{
    Stand,
    Walk,

    /// <summary>Standing, worn out.</summary>
    Slump,

    /// <summary>Walking, worn out.</summary>
    Trudge,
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
/// A character put together from illustrated layers that bend with its joints. Everyone in the colony
/// shares it: whoever controls the character says what it does and how it feels, and the rig only shows
/// it. Its origin is at the character's feet, and it faces right until it is turned.
/// </summary>
/// <remarks>
/// The joints under <c>Lean/Body</c> are animated, and each <see cref="BentSprite"/> follows some of them.
/// Its <c>layer</c> metadata names the part of the look and the picture it shows.
/// </remarks>
public partial class CharacterRig : Node2D
{
    private const string Suit = "diving_suit";
    private const double BlendSeconds = 0.22;

    // How far the body tips toward where it swims, and how fast it does so.
    private static readonly float SwimLean = Mathf.DegToRad(66);
    private const float LeanSpeed = 4;

    // The helmet is not much larger than a head, so the face is drawn smaller to show whole in its window.
    private static readonly Transform2D PersonInHelmet = new(0, new Vector2(0.86f, 0.86f), 0, new Vector2(0.4f, -1.5f));

    private AnimationPlayer _animation = null!;
    private Node2D _lean = null!;
    private Node2D _head = null!;
    private Sprite2D _skull = null!;
    private CharacterFace _face = null!;
    private Sprite2D _hair = null!;
    private CanvasItem[] _suitOnly = [];
    private CpuParticles2D _bubbles = null!;
    private BentSprite[] _layers = [];
    private CharacterLook _look = null!;
    private string _person = "";
    private CharacterPose _pose;
    private bool _wearsSuit;
    private float _targetLean;

    public override void _Ready()
    {
        _animation = GetNode<AnimationPlayer>("Animation");
        _lean = GetNode<Node2D>("Lean");
        _head = GetNode<Node2D>("%Person");
        _skull = GetNode<Sprite2D>("%Skull");
        _face = GetNode<CharacterFace>("%Face");
        _hair = GetNode<Sprite2D>("%Hair");
        _suitOnly = [GetNode<CanvasItem>("%HelmetBack"), GetNode<CanvasItem>("%Helmet")];
        _bubbles = GetNode<CpuParticles2D>("%Bubbles");
        _layers = [.. _lean.GetChildren().OfType<BentSprite>()];
        _animation.Play(nameof(CharacterPose.Stand));
        Person = "player";
    }

    /// <summary>Who it is: the name of a folder in <c>characters/people</c> with a look.</summary>
    public string Person
    {
        get => _person;
        set
        {
            _person = value;
            _look = GD.Load<CharacterLook>($"res://characters/people/{value}/look.tres");
            _skull.Texture = LitTexture.Load($"res://characters/people/{_look.Body}/head");
            _face.Load(_look.Body);
            _hair.Texture = LitTexture.Load($"res://characters/people/{_look.Hair}/hair");
            LoadLayers();
        }
    }

    /// <summary>What the face shows.</summary>
    public void Feel(FaceExpression expression) => _face.Show(expression);

    /// <summary>Changes between work clothes and a diving suit.</summary>
    public void WearSuit(bool wearsSuit)
    {
        if (wearsSuit == _wearsSuit)
        {
            return;
        }

        _wearsSuit = wearsSuit;
        _head.Transform = wearsSuit ? PersonInHelmet : Transform2D.Identity;
        foreach (var item in _suitOnly)
        {
            item.Visible = wearsSuit;
        }

        LoadLayers();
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

    private void LoadLayers()
    {
        foreach (var layer in _layers)
        {
            var (part, picture) = layer.GetMeta("layer").AsString().Split('/') is [var first, var second]
                ? (first, second)
                : throw new InvalidOperationException($"The layer metadata of {layer.Name} must read part/picture.");

            // The suit covers all skin below the head.
            layer.Visible = !_wearsSuit || part != "body";
            var folder = part switch
            {
                "body" => $"people/{_look.Body}",
                "gear" => $"outfits/{(_wearsSuit ? Suit : _look.Gear)}",
                _ => $"outfits/{(_wearsSuit ? Suit : _look.Outfit)}",
            };
            layer.Picture = LitTexture.Load($"res://characters/{folder}/{picture}");
        }
    }
}
