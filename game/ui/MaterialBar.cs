using System.Collections.Generic;
using Abyssal.Building;
using Abyssal.Simulation.World;
using Godot;

namespace Abyssal.Ui;

/// <summary>Shows the solids that can be placed, the number key of each, and which one is selected.</summary>
public partial class MaterialBar : PanelContainer
{
    private const int IconSize = 40;

    private static readonly StringName SlotStyle = "Slot";
    private static readonly StringName SelectedSlotStyle = "SelectedSlot";

    private readonly List<PanelContainer> _slots = [];
    private Label _name = null!;
    private IReadOnlyList<TileMaterial> _materials = [];

    public void Setup(BuildTool buildTool)
    {
        _name = GetNode<Label>("Rows/Name");
        _materials = buildTool.Placeable;
        var items = GetNode<Container>("Rows/Items");
        for (var i = 0; i < _materials.Count; i++)
        {
            var slot = new PanelContainer();
            slot.AddChild(CreateIcon(_materials[i]));
            slot.AddChild(new Label
            {
                Text = $"{i + 1}",
                ThemeTypeVariation = "SlotKey",
                SizeFlagsHorizontal = SizeFlags.ShrinkBegin,
                SizeFlagsVertical = SizeFlags.ShrinkBegin,
            });
            items.AddChild(slot);
            _slots.Add(slot);
        }

        buildTool.SelectionChanged += Highlight;
        Highlight(0);
    }

    /// <summary>The material's picture, or its plain color while it has none.</summary>
    private static Control CreateIcon(TileMaterial material)
    {
        var path = $"res://ui/materials/{material.Id}.png";
        var size = new Vector2(IconSize, IconSize);
        return ResourceLoader.Exists(path)
            ? new TextureRect
            {
                Texture = GD.Load<Texture2D>(path),
                ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
                CustomMinimumSize = size,
            }
            : new ColorRect { Color = Color.FromHtml(material.Color), CustomMinimumSize = size };
    }

    private void Highlight(int selected)
    {
        _name.Text = _materials[selected].Name;
        for (var i = 0; i < _slots.Count; i++)
        {
            _slots[i].ThemeTypeVariation = i == selected ? SelectedSlotStyle : SlotStyle;
        }
    }
}
