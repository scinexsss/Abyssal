using Abyssal.Lighting;
using Godot;

namespace Abyssal.Characters;

/// <summary>What a character's face shows. The order is that of EXPRESSIONS in art/blender/characters.py.</summary>
public enum FaceExpression
{
    Calm,
    Happy,
    Focused,
    Tired,
    Stressed,
    Sad,
    Surprised,
    Asleep,
}

/// <summary>
/// The face of a character, which blinks on its own. Its picture has one frame for each expression, and
/// after those the same ones with closed eyes.
/// </summary>
public partial class CharacterFace : Sprite2D
{
    private const double BlinkSeconds = 0.12;

    private FaceExpression _expression;
    private double _untilBlink;

    /// <summary>Shows the face of one of the people in <c>characters/people</c>.</summary>
    public void Load(string person) => Texture = LitTexture.Load($"res://characters/people/{person}/face");

    public void Show(FaceExpression expression) => _expression = expression;

    public override void _Process(double delta)
    {
        _untilBlink -= delta;
        if (_untilBlink < -BlinkSeconds)
        {
            _untilBlink = GD.RandRange(1.5, 5.5);
        }

        Frame = (int)_expression + (_untilBlink < 0 ? Hframes * Vframes / 2 : 0);
    }
}
