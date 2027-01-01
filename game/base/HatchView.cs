using Godot;

namespace Abyssal.Base;

/// <summary>A sliding hatch, two tiles high. It blocks the way unless it is open.</summary>
public partial class HatchView : StaticBody2D
{
    // Share of the door that still shows at the top when it is open.
    private const float OpenHeight = 0.08f;
    private const double SlideSeconds = 0.6;

    private CollisionShape2D _shape = null!;
    private Sprite2D _door = null!;
    private Vector2 _doorSize;
    private Tween? _slide;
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
            Slide(value ? _doorSize.Y * OpenHeight : _doorSize.Y);
        }
    }

    public override void _Ready()
    {
        _shape = GetNode<CollisionShape2D>("Shape");
        _door = GetNode<Sprite2D>("Door");
        _doorSize = _door.RegionRect.Size;
    }

    /// <summary>Raises the door into the hull above, where it disappears, or lowers it.</summary>
    private void Slide(float shownHeight)
    {
        var shown = new Rect2(0, _doorSize.Y - shownHeight, _doorSize.X, shownHeight);
        _slide?.Kill();
        _slide = CreateTween().SetTrans(Tween.TransitionType.Sine);
        _slide.TweenProperty(_door, "region_rect", shown, SlideSeconds);
    }
}
