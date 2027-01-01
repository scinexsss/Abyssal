using Abyssal.Base;
using Abyssal.Wildlife;
using Godot;

namespace Abyssal.Ui;

/// <summary>Shows what the player can do with the fixture, fish or plant beside them.</summary>
public partial class PromptPanel : PanelContainer
{
    private Label _label = null!;
    private FixtureControls _fixtures = null!;
    private WildlifeControls _wildlife = null!;

    public void Setup(FixtureControls fixtures, WildlifeControls wildlife)
    {
        _label = GetNode<Label>("Label");
        _fixtures = fixtures;
        _wildlife = wildlife;
    }

    public override void _Process(double delta)
    {
        var prompt = _fixtures.Prompt ?? _wildlife.Prompt;
        Visible = prompt is not null;
        if (Visible && _label.Text != prompt)
        {
            _label.Text = prompt;
            ResetSize();
        }
    }
}
