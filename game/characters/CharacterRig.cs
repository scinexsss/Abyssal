using Godot;

namespace Abyssal.Characters;

/// <summary>What a character is doing with its body. Each one has an animation of the same name in every figure.</summary>
public enum CharacterPose
{
    Stand,
    Walk,
    Run,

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
/// A person in the colony, in uniform or in a diving suit. Everyone shares it: whoever controls the
/// character says what it does and how it feels, and the rig only shows it. Its origin is at the
/// character's feet, and it faces right until it is turned.
/// </summary>
public partial class CharacterRig : Node2D
{
    // How far the body tips toward where it swims.
    private static readonly float SwimLean = Mathf.DegToRad(66);

    private CharacterFigure _inUniform = null!;
    private CharacterFigure _inSuit = null!;
    private CharacterFigure _shown = null!;
    private string _person = "";

    public override void _Ready()
    {
        _inUniform = GetNode<CharacterFigure>("InUniform");
        _inSuit = GetNode<CharacterFigure>("InSuit");
        _shown = _inUniform;
        _inSuit.ProcessMode = ProcessModeEnum.Disabled;
        Person = "player";
    }

    /// <summary>Who it is: the name of a folder in <c>characters/people</c> with a look.</summary>
    public string Person
    {
        get => _person;
        set
        {
            _person = value;
            var look = GD.Load<CharacterLook>($"res://characters/people/{value}/look.tres");
            _inUniform.Wear(look);
            _inSuit.Wear(look);
        }
    }

    /// <summary>Whether the character is under water.</summary>
    public bool IsSubmerged
    {
        set => _inUniform.IsSubmerged = _inSuit.IsSubmerged = value;
    }

    /// <summary>What the face shows.</summary>
    public void Feel(FaceExpression expression)
    {
        _inUniform.Feel(expression);
        _inSuit.Feel(expression);
    }

    /// <summary>Changes between the uniform and a diving suit.</summary>
    public void WearSuit(bool wearsSuit)
    {
        var figure = wearsSuit ? _inSuit : _inUniform;
        if (figure == _shown)
        {
            return;
        }

        _shown.Visible = false;
        _shown.ProcessMode = ProcessModeEnum.Disabled;
        figure.Visible = true;
        figure.ProcessMode = ProcessModeEnum.Inherit;
        _shown = figure;
    }

    /// <summary>Turns the character to the left or right. Zero leaves it as it is.</summary>
    public void Face(float direction)
    {
        if (direction != 0)
        {
            Scale = new Vector2(Mathf.Sign(direction), 1);
        }
    }

    /// <param name="pose">The movement to show. Use <see cref="Walk"/> to move along the ground.</param>
    /// <param name="pace">Speed of the movement, where 1 is as animated and 0 holds still.</param>
    public void Show(CharacterPose pose, float pace = 1)
    {
        _shown.TargetLean = 0;
        _shown.Show(pose, pace);
    }

    /// <summary>Shows walking or running, with steps that fit the speed.</summary>
    /// <param name="speed">Speed along the ground in meters per second.</param>
    /// <param name="isTired">Whether the character drags itself along.</param>
    public void Walk(float speed, bool isTired = false)
    {
        var runs = speed > (_shown.WalkSpeed + _shown.RunSpeed) / 2;
        var pose = isTired ? CharacterPose.Trudge : runs ? CharacterPose.Run : CharacterPose.Walk;
        Show(pose, speed / (runs ? _shown.RunSpeed : _shown.WalkSpeed));
    }

    /// <summary>Shows swimming in a direction, where the length is the share of full speed.</summary>
    public void Swim(Vector2 direction)
    {
        _shown.Show(CharacterPose.Swim, 0.35f + 0.9f * direction.Length());

        // Upright when treading water or rising, and flat or head down when moving along or down.
        _shown.TargetLean = SwimLean * (Mathf.Abs(direction.X) + 1.6f * Mathf.Max(0, direction.Y));
    }
}
