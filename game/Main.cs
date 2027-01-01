using Abyssal.Base;
using Abyssal.Building;
using Abyssal.Crew;
using Abyssal.Gameplay.Base;
using Abyssal.Gameplay.Crew;
using Abyssal.Gameplay.Player;
using Abyssal.Gameplay.Wildlife;
using Abyssal.Lighting;
using Abyssal.Ocean;
using Abyssal.Player;
using Abyssal.Simulation.World;
using Abyssal.Ui;
using Abyssal.World;
using Godot;

namespace Abyssal;

/// <summary>Creates the world and the starting base, connects the scene's parts to them and advances them.</summary>
public partial class Main : Node2D
{
    private TileWorld _world = null!;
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
        var pressure = new TilePressure(world, map.PressureAtTop(materials), map.TemperatureKelvin);

        _world = world;
        _oceanLife = new OceanLife(WildlifeDefinitions.Load(), world, _base);
        var playerSettings = PlayerSettings.Load();
        var crewDefinitions = CrewDefinitions.LoadDefault();
        var breathing = new Breathing(playerSettings, world, materials[layout.Oxygen], _base);
        var lockOperator = new LockOperator(_base.WaterLock);
        _crew = new BaseCrew(
            BaseCrewPlan.Load(), crewDefinitions, playerSettings, world, _base, _oceanLife, breathing, lockOperator);

        var player = _player = GetNode<PlayerCharacter>("Player");
        player.Setup(
            world,
            _base,
            new PlayerState(playerSettings, crewDefinitions, breathing, _base));
        lockOperator.Watch(player);

        var view = GetNode<TileWorldView>("World");
        view.Show(world, backWall, _base.WaterLock);
        GetNode<SeabedScenery>("Scenery").Setup(world, backWall, view);
        GetNode<BaseView>("Base").Show(_base);
        GetNode<CrewView>("Crew").Show(_crew.System, world, _base);
        GetNode<OceanBackground>("Ocean").Setup(player.Position.Y);
        GetNode<WorldLighting>("Lighting").Setup(world, backWall);
        var controls = GetNode<FixtureControls>("FixtureControls");
        controls.Setup(_base, lockOperator, player);
        var buildTool = GetNode<BuildTool>("BuildTool");
        buildTool.Setup(world, _base, _crew.System, player);
        GetNode<Hud>("Hud").Setup(world, _base, player.State, _crew.System, pressure, buildTool, controls);
    }

    public override void _PhysicsProcess(double delta)
    {
        _base.Advance(delta);
        var position = _player.Position / WorldScale.PixelsPerTile;
        _oceanLife.Advance(new(position.X, position.Y), !_world[_player.Tile].IsDry(_world.Materials), delta);
        _crew.Advance(delta);
    }
}
