using System.Linq;
using Abyssal.Base;
using Abyssal.Building;
using Abyssal.Crew;
using Abyssal.Gameplay.Base;
using Abyssal.Gameplay.Crew;
using Abyssal.Gameplay.Player;
using Abyssal.Gameplay.Wildlife;
using Abyssal.Lighting;
using Abyssal.Ocean;
using Abyssal.Overlays;
using Abyssal.Player;
using Abyssal.Sight;
using Abyssal.Simulation.World;
using Abyssal.Ui;
using Abyssal.Wildlife;
using Abyssal.World;
using Godot;

namespace Abyssal;

/// <summary>Creates the world and the starting base, connects the scene's parts to them and advances them.</summary>
public partial class Main : Node2D
{
    private ResearchBase _base = null!;
    private OceanLife _oceanLife = null!;
    private BaseCrew _crew = null!;
    private PlayerCharacter _player = null!;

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

        _oceanLife = new OceanLife(WildlifeDefinitions.Load(), world, _base);
        var playerSettings = PlayerSettings.Load();
        var crewDefinitions = CrewDefinitions.LoadDefault();
        var breathing = new Breathing(playerSettings, world, materials[layout.Oxygen], _base);
        var lockOperator = new LockOperator(_base.WaterLock);
        _crew = new BaseCrew(
            BaseCrewPlan.Load(), crewDefinitions, playerSettings, world, _base, _oceanLife, breathing, lockOperator);

        _player = GetNode<PlayerCharacter>("Player");
        _player.Setup(
            world,
            _base,
            new PlayerState(playerSettings, crewDefinitions, breathing, _base));
        lockOperator.Watch(_player);

        var view = GetNode<TileWorldView>("World");
        var sediment = GetNode<SedimentView>("World/Sediment");
        sediment.Setup(world, view);
        GetNode<FoundationView>("World/Foundations").Setup(
            new Foundations(FoundationSettings.Load(), world, _base.IsInside), view);
        view.Show(world, backWall, _base.WaterLock);
        GetNode<SeabedScenery>("Scenery").Setup(world, backWall, view, sediment, _oceanLife.Plants);
        GetNode<WildlifeView>("Wildlife").Show(_oceanLife);
        GetNode<BaseView>("Base").Show(_base);
        GetNode<CrewView>("Crew").Show(_crew.System, world, _base);
        GetNode<OceanBackground>("Ocean").Setup(_player.Position.Y);
        var lighting = GetNode<WorldLighting>("Lighting");
        lighting.Setup(world, backWall);
        var sight = GetNode<PlayerSight>("Sight");
        sight.Setup(world, backWall, _base.WaterLock, _player);
        GetNode<PowerLights>("PowerLights").Setup(_base.Power, lighting, view.Hull);
        var controls = GetNode<FixtureControls>("FixtureControls");
        controls.Setup(_base, lockOperator, _player);
        var wildlifeControls = GetNode<WildlifeControls>("WildlifeControls");
        wildlifeControls.Setup(_oceanLife, _player, controls);
        var buildTool = GetNode<BuildTool>("BuildTool");
        buildTool.Setup(world, _base, _crew.System, _player);
        var overlay = GetNode<OverlayView>("Overlay");
        overlay.Setup(world, pressure, materials[layout.Oxygen]);
        GetNode<Hud>("Hud").Setup(world, _base, _player.State, _crew.System, pressure, buildTool, controls, wildlifeControls, overlay, sight);
    }

    public override void _PhysicsProcess(double delta)
    {
        _base.Advance(delta);
        var player = _player.Position / WorldScale.PixelsPerTile;
        _oceanLife.Advance(new(player.X, player.Y), _player.IsInOpenWater, delta);
        _crew.Advance(delta);
    }
}
