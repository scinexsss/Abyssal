using Abyssal.Gameplay.Base;
using Abyssal.Gameplay.Crew;
using Abyssal.Simulation.World;
using Godot;

namespace Abyssal.Crew;

/// <summary>Draws everyone in the crew.</summary>
public partial class CrewView : Node2D
{
    [Export] public PackedScene MemberScene { get; set; } = null!;

    public void Show(CrewSystem crew, TileWorld world, ResearchBase researchBase)
    {
        foreach (var member in crew.Members)
        {
            var view = MemberScene.Instantiate<CrewMemberView>();
            AddChild(view);
            view.Setup(member, world, researchBase);
        }
    }
}
