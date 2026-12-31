using Abyssal.Gameplay.Base;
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
        Base = BaseLayout.Load().Build(World, materials[map.Ocean], FixtureCatalog.Load());
    }

    public TileWorld World { get; }

    public ResearchBase Base { get; }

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
