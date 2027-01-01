using Abyssal.Gameplay.Base;
using Abyssal.Gameplay.Crew;
using Abyssal.Simulation.World;
using Godot;

namespace Abyssal.Crew;

/// <summary>Draws everyone in the crew.</summary>
public partial class CrewView : Node2D
{
    [Export] public PackedScene MemberScene { get; set; } = null!;

    /// <summary>The folder in <c>characters</c> with the look of each member, in order.</summary>
    [Export] public string[] Looks { get; set; } = ["mara", "tomas"];

    public void Show(CrewSystem crew, TileWorld world, ResearchBase researchBase)
    {
        foreach (var member in crew.Members)
        {
            var view = MemberScene.Instantiate<CrewMemberView>();
            AddChild(view);
            view.Setup(member, Looks[(member.Id - 1) % Looks.Length], world, researchBase);
        }
    }
}
