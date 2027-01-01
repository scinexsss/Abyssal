using Abyssal.Gameplay.Crew;
using Godot;

namespace Abyssal.Ui;

/// <summary>Shows how everyone in the crew is doing.</summary>
public partial class CrewPanel : PanelContainer
{
    [Export] public PackedScene EntryScene { get; set; } = null!;

    public void Setup(CrewSystem crew)
    {
        foreach (var member in crew.Members)
        {
            var entry = EntryScene.Instantiate<CrewEntry>();
            GetNode("Rows").AddChild(entry);
            entry.Setup(member, crew.Definitions);
        }
    }
}
