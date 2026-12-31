using Abyssal.Building;
using Abyssal.Simulation.World;
using Godot;

namespace Abyssal.Ui;

/// <summary>Holds the on-screen panels and gives them what they show.</summary>
public partial class Hud : CanvasLayer
{
    public void Setup(TileWorld world, TilePressure pressure, BuildTool buildTool)
    {
        GetNode<TileInspector>("TileInspector").Setup(world, pressure, buildTool);
        GetNode<MaterialBar>("MaterialBar").Setup(buildTool);
    }
}
