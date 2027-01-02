using Abyssal.Base;
using Abyssal.Building;
using Abyssal.Gameplay.Base;
using Abyssal.Gameplay.Crew;
using Abyssal.Gameplay.Player;
using Abyssal.Lighting;
using Abyssal.Overlays;
using Abyssal.Simulation.World;
using Abyssal.Wildlife;
using Godot;

namespace Abyssal.Ui;

/// <summary>Holds the on-screen panels and gives them what they show.</summary>
public partial class Hud : CanvasLayer
{
    public void Setup(
        TileWorld world,
        ResearchBase researchBase,
        PlayerState player,
        CrewSystem crew,
        TilePressure pressure,
        BuildTool buildTool,
        FixtureControls controls,
        WildlifeControls wildlifeControls,
        OverlayView overlay,
        WorldLighting lighting)
    {
        GetNode<TileInspector>("TileInspector").Setup(world, researchBase, pressure, buildTool, lighting);
        GetNode<OverlayBar>("Tools/OverlayBar").Setup(overlay);
        GetNode<MaterialBar>("Tools/MaterialBar").Setup(buildTool);
        GetNode<StatusPanel>("Side/Status").Setup(researchBase, player);
        GetNode<CrewPanel>("Side/Crew").Setup(crew);
        GetNode<PromptPanel>("Prompt").Setup(controls, wildlifeControls);
    }
}
