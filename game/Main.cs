using Abyssal.Building;
using Abyssal.Player;
using Abyssal.Simulation.World;
using Abyssal.Ui;
using Abyssal.World;
using Godot;

namespace Abyssal;

/// <summary>Creates the world and connects the scene's parts to it.</summary>
public partial class Main : Node2D
{
    // How far above the seabed the player starts, in tiles.
    private const int StartHeight = 4;

    public override void _Ready()
    {
        var materials = MaterialCatalog.Load();
        var map = TestMap.Load();
        var world = map.Generate(materials);
        var pressure = new TilePressure(world, map.PressureAtTop(materials), map.TemperatureKelvin);

        var player = GetNode<PlayerCharacter>("Player");
        player.Position = WorldScale.CenterOf(FindStart(world));
        player.LimitCameraTo(world.Width, world.Height);

        GetNode<TileWorldView>("World").Show(world);
        var buildTool = GetNode<BuildTool>("BuildTool");
        buildTool.Setup(world, player);
        GetNode<Hud>("Hud").Setup(world, pressure, buildTool);
    }

    private static TilePosition FindStart(TileWorld world)
    {
        var x = world.Width / 2;
        var y = 0;
        while (y < world.Height - 1 && world[new(x, y)].Main(MaterialPhase.Solid, world.Materials) is null)
        {
            y++;
        }

        return new TilePosition(x, Mathf.Max(1, y - StartHeight));
    }
}
