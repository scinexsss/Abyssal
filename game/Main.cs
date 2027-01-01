using System.Linq;
using Abyssal.Base;
using Abyssal.Building;
using Abyssal.Gameplay.Base;
using Abyssal.Gameplay.Crew;
using Abyssal.Gameplay.Player;
using Abyssal.Lighting;
using Abyssal.Ocean;
using Abyssal.Overlays;
using Abyssal.Player;
using Abyssal.Simulation.World;
using Abyssal.Ui;
using Abyssal.World;
using Godot;

namespace Abyssal;

/// <summary>Creates the world and the starting base, connects the scene's parts to them and advances them.</summary>
public partial class Main : Node2D
{
    private ResearchBase _base = null!;

    public override void _Ready()
    {
        var materials = MaterialCatalog.Load();
        var map = TestMap.Load();
        var world = map.Generate(materials);

        // The back wall continues the ground downward, so it must not see the hull as ground.
        var backWall = new BackWall(world);
        var layout = BaseLayout.Load();
        _base = layout.Build(world, materials[map.Ocean], FixtureCatalog.Load());
        backWall.Cover(_base.Structure, materials[layout.Hull]);
        backWall.Glaze(_base.Fixtures.Where(fixture => fixture.Definition.Window).SelectMany(fixture => fixture.Area.Tiles()));
        var pressure = new TilePressure(world, map.PressureAtTop(materials), map.TemperatureKelvin);

        var player = GetNode<PlayerCharacter>("Player");
        player.Setup(
            world,
            _base,
            new PlayerState(PlayerSettings.Load(), CrewDefinitions.LoadDefault(), world, materials[layout.Oxygen], _base));

        var view = GetNode<TileWorldView>("World");
        view.Show(world, backWall, _base.WaterLock);
        GetNode<SeabedScenery>("Scenery").Setup(world, backWall, view);
        GetNode<BaseView>("Base").Show(_base);
        GetNode<OceanBackground>("Ocean").Setup(player.Position.Y);
        var lighting = GetNode<WorldLighting>("Lighting");
        lighting.Setup(world, backWall);
        GetNode<PowerLights>("PowerLights").Setup(_base.Power, lighting, view.Hull);
        var controls = GetNode<FixtureControls>("FixtureControls");
        controls.Setup(_base, player);
        var buildTool = GetNode<BuildTool>("BuildTool");
        buildTool.Setup(world, _base, player);
        var overlay = GetNode<OverlayView>("Overlay");
        overlay.Setup(world, pressure, materials[layout.Oxygen]);
        GetNode<Hud>("Hud").Setup(world, _base, player.State, pressure, buildTool, controls, overlay);
    }

    public override void _PhysicsProcess(double delta) => _base.Advance(delta);
}
