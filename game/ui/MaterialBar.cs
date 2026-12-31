using Abyssal.Building;
using Godot;

namespace Abyssal.Ui;

/// <summary>Shows the solids that can be placed, the number key of each, and which one is selected.</summary>
public partial class MaterialBar : PanelContainer
{
    private static readonly Color UnselectedTint = new(1, 1, 1, 0.45f);

    private Container _items = null!;

    public void Setup(BuildTool buildTool)
    {
        _items = GetNode<Container>("Items");
        for (var i = 0; i < buildTool.Placeable.Count; i++)
        {
            var material = buildTool.Placeable[i];
            var item = new HBoxContainer();
            item.AddChild(new ColorRect
            {
                Color = Color.FromHtml(material.Color),
                CustomMinimumSize = new Vector2(20, 20),
                SizeFlagsVertical = SizeFlags.ShrinkCenter,
            });
            item.AddChild(new Label { Text = $"{i + 1}  {material.Name}" });
            _items.AddChild(item);
        }

        buildTool.SelectionChanged += Highlight;
        Highlight(0);
    }

    private void Highlight(int selected)
    {
        for (var i = 0; i < _items.GetChildCount(); i++)
        {
            _items.GetChild<Control>(i).Modulate = i == selected ? Colors.White : UnselectedTint;
        }
    }
}
