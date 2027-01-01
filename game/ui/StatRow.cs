using Godot;

namespace Abyssal.Ui;

/// <summary>One line of a <see cref="StatusPanel"/>: an icon, a name, a bar where it makes sense, and a value.</summary>
public partial class StatRow : HBoxContainer
{
    // At or below this share, a value is shown as a warning.
    private const double LowShare = 0.3;

    private static readonly Color LowTint = new(0.95f, 0.42f, 0.26f);

    private TextureRect _icon = null!;
    private ProgressBar _bar = null!;
    private Label _value = null!;

    /// <summary>Color of the icon and bar while there is nothing to warn about.</summary>
    [Export] public Color Tint { get; set; } = new(0.42f, 0.74f, 0.76f);

    [Export] public Texture2D? Icon { get; set; }

    [Export] public string Caption { get; set; } = "";

    /// <summary>Whether the value is a share of something, which the bar shows.</summary>
    [Export] public bool HasBar { get; set; } = true;

    public override void _Ready()
    {
        _icon = GetNode<TextureRect>("Icon");
        _bar = GetNode<ProgressBar>("Bar");
        _value = GetNode<Label>("Value");
        _icon.Texture = Icon;
        _icon.SelfModulate = Tint;
        _bar.SelfModulate = HasBar ? Colors.White : Colors.Transparent;
        ShowCaption(Caption);
    }

    public void ShowCaption(string caption) => GetNode<Label>("Caption").Text = caption;

    public void ShowText(string text) => _value.Text = text;

    /// <summary>Shows a share from 0 to 1.</summary>
    public void ShowShare(double share)
    {
        var tint = share <= LowShare ? LowTint : Tint;
        _value.Text = share.ToString("0%");
        _bar.Value = share;
        _bar.Modulate = tint;
        _icon.SelfModulate = tint;
    }
}
