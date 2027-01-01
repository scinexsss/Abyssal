using Abyssal.Overlays;
using Godot;

namespace Abyssal.Ui;

/// <summary>Buttons that show and hide the overlays, and the scale of the one that is shown.</summary>
public partial class OverlayBar : PanelContainer
{
    private OverlayView _view = null!;
    private (Overlay Overlay, Button Button)[] _buttons = [];
    private Control _legend = null!;
    private ShaderMaterial _scale = null!;
    private Label _low = null!;
    private Label _high = null!;

    public void Setup(OverlayView view)
    {
        _view = view;
        _legend = GetNode<Control>("Rows/Legend");
        _scale = (ShaderMaterial)GetNode<ColorRect>("Rows/Legend/Scale").Material;
        _low = GetNode<Label>("Rows/Legend/Ends/Low");
        _high = GetNode<Label>("Rows/Legend/Ends/High");
        _buttons =
        [
            (Overlay.Pressure, GetNode<Button>("Rows/Buttons/Pressure")),
            (Overlay.Oxygen, GetNode<Button>("Rows/Buttons/Oxygen")),
        ];
        foreach (var (overlay, button) in _buttons)
        {
            button.Pressed += () => view.Toggle(overlay);
        }

        view.Changed += Show;
    }

    private void Show(Overlay current)
    {
        foreach (var (overlay, button) in _buttons)
        {
            button.SetPressedNoSignal(overlay == current);
        }

        _legend.Visible = current != Overlay.None;
        (_low.Text, _high.Text) = _view.ScaleOf(current);
        _scale.SetShaderParameter("overlay", (int)current);

        // A hidden legend leaves the panel too tall until it is asked to shrink.
        ResetSize();
    }
}
