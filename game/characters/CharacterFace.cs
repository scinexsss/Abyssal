using Abyssal.Lighting;
using Godot;

namespace Abyssal.Characters;

/// <summary>What a character's face shows.</summary>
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
/// The head of a character, with eyes, brows and a mouth that change on their own. The layers are in
/// <c>face.png</c>, one row each. Its columns must match art/blender/characters.py.
/// </summary>
public partial class CharacterFace : Node2D
{
    private const int Columns = 5;
    private const double BlinkSeconds = 0.12;

    private Sprite2D _skull = null!;
    private Sprite2D _eyes = null!;
    private Sprite2D _brows = null!;
    private Sprite2D _mouth = null!;
    private FaceExpression _expression;
    private double _untilBlink;

    private enum Eyes
    {
        Open,
        Tired,
        Closed,
        Happy,
        Wide,
    }

    private enum Brows
    {
        Calm,
        Worried,
        Focused,
        Raised,
        Sad,
    }

    private enum Mouth
    {
        Calm,
        Smile,
        Frown,
        Open,
        Teeth,
    }

    public override void _Ready()
    {
        _skull = GetNode<Sprite2D>("Skull");
        _eyes = GetNode<Sprite2D>("Eyes");
        _brows = GetNode<Sprite2D>("Brows");
        _mouth = GetNode<Sprite2D>("Mouth");
        Show(FaceExpression.Calm);
    }

    /// <summary>Shows the face of one of the people in the folders beside this script.</summary>
    public void Load(string person)
    {
        _skull.Texture = LitTexture.Load($"res://characters/{person}/head");
        var layers = GD.Load<Texture2D>($"res://characters/{person}/face.png");
        foreach (var layer in new[] { _eyes, _brows, _mouth })
        {
            layer.Texture = layers;
        }
    }

    public void Show(FaceExpression expression)
    {
        _expression = expression;
        var (_, brows, mouth) = LayersOf(expression);
        _brows.Frame = Columns + (int)brows;
        _mouth.Frame = 2 * Columns + (int)mouth;
    }

    public override void _Process(double delta)
    {
        _untilBlink -= delta;
        if (_untilBlink < -BlinkSeconds)
        {
            _untilBlink = GD.RandRange(1.5, 5.5);
        }

        var (eyes, _, _) = LayersOf(_expression);
        _eyes.Frame = (int)(_untilBlink < 0 && eyes != Eyes.Happy ? Eyes.Closed : eyes);
    }

    private static (Eyes Eyes, Brows Brows, Mouth Mouth) LayersOf(FaceExpression expression) => expression switch
    {
        FaceExpression.Happy => (Eyes.Happy, Brows.Raised, Mouth.Smile),
        FaceExpression.Focused => (Eyes.Open, Brows.Focused, Mouth.Calm),
        FaceExpression.Tired => (Eyes.Tired, Brows.Sad, Mouth.Frown),
        FaceExpression.Stressed => (Eyes.Wide, Brows.Worried, Mouth.Teeth),
        FaceExpression.Sad => (Eyes.Open, Brows.Sad, Mouth.Frown),
        FaceExpression.Surprised => (Eyes.Wide, Brows.Raised, Mouth.Open),
        FaceExpression.Asleep => (Eyes.Closed, Brows.Calm, Mouth.Calm),
        _ => (Eyes.Open, Brows.Calm, Mouth.Smile),
    };
}
