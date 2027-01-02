using Abyssal.Gameplay.Exploration;
using Abyssal.Simulation.World;
using Xunit;

namespace Abyssal.Gameplay.Tests.Exploration;

public class ExploredMapTests
{
    private static readonly TilePosition Tile = new(5, 3);

    private readonly ExploredMap _map = new(new TileWorld(2, 1, MaterialCatalog.Load()));

    [Fact]
    public void StartsUnseen() => Assert.Equal(0, _map[Tile]);

    [Fact]
    public void RemembersTheBestView()
    {
        _map.See(Tile, 0.4f);
        _map.See(Tile, 1);
        _map.See(Tile, 0.2f);

        Assert.Equal(1, _map[Tile]);
    }

    [Fact]
    public void SeeingOneTileLeavesTheOthersUnseen()
    {
        _map.See(Tile, 1);

        Assert.Equal(0, _map[new(Tile.X + 1, Tile.Y)]);
        Assert.Equal(0, _map[new(Tile.X, Tile.Y + 1)]);
    }
}
