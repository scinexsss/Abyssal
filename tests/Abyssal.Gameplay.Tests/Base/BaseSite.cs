using System.Linq;
using Abyssal.Gameplay.Base;
using Abyssal.Gameplay.Player;
using Abyssal.Simulation.World;

namespace Abyssal.Gameplay.Tests.Base;

/// <summary>The game's own starting base, built in the game's own map.</summary>
internal sealed class BaseSite
{
    public BaseSite()
    {
        var materials = MaterialCatalog.Load();
        var map = TestMap.Load();
        World = map.Generate(materials);
        Base = BaseLayout.Load().Build(World, materials[map.Ocean], FixtureCatalog.Load(), DecorationCatalog.Load());
    }

    public TileWorld World { get; }

    public Breathing Breathing => new(PlayerSettings.Load(), World, World.Materials["oxygen"], Base);

    public ResearchBase Base { get; }

    public Fixture Find(string id) => Base.Fixtures.First(fixture => fixture.Definition.Id == id);

    /// <summary>Advances the base in the steps that the game uses.</summary>
    public void Run(double seconds)
    {
        const int StepsPerSecond = 60;
        for (var i = 0; i < seconds * StepsPerSecond; i++)
        {
            Base.Advance(1.0 / StepsPerSecond);
        }
    }

    public float MassIn(TileArea area, string material)
    {
        var mass = 0f;
        foreach (var tile in area.Tiles())
        {
            mass += World[tile].MassOf(World.Materials[material]);
        }

        return mass;
    }

    public bool IsSolid(TilePosition tile) => World[tile].Main(MaterialPhase.Solid, World.Materials) is not null;
}
