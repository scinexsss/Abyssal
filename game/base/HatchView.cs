using Godot;

namespace Abyssal.Base;

/// <summary>A sliding hatch, two tiles high. It blocks the way unless it is open.</summary>
public partial class HatchView : StaticBody2D
{
    // Share of the door that still shows at the top when it is open.
    private const float OpenHeight = 0.12f;
    private const double SlideSeconds = 0.35;

    private CollisionShape2D _shape = null!;
    private Node2D _door = null!;
    private bool _isOpen;

    public bool IsOpen
    {
        get => _isOpen;
        set
        {
            if (value == _isOpen)
            {
                return;
            }

            _isOpen = value;
            _shape.SetDeferred(CollisionShape2D.PropertyName.Disabled, value);
            CreateTween().TweenProperty(_door, "scale:y", value ? OpenHeight : 1, SlideSeconds);
        }
    }

    public override void _Ready()
    {
        _shape = GetNode<CollisionShape2D>("Shape");
        _door = GetNode<Node2D>("Door");
    }
}
