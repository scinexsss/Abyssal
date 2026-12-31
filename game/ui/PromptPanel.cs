using Abyssal.Base;
using Godot;

namespace Abyssal.Ui;

/// <summary>Shows what the player can do with the fixture beside them.</summary>
public partial class PromptPanel : PanelContainer
{
    private Label _label = null!;
    private FixtureControls _controls = null!;

    public void Setup(FixtureControls controls)
    {
        _label = GetNode<Label>("Label");
        _controls = controls;
    }

    public override void _Process(double delta)
    {
        Visible = _controls.Prompt is not null;
        if (Visible && _label.Text != _controls.Prompt)
        {
            _label.Text = _controls.Prompt;
            ResetSize();
        }
    }
}
