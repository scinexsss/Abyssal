using System;
using System.Collections.Generic;
using Abyssal.Simulation.World;
using Xunit;

namespace Abyssal.Simulation.Tests;

public class TileWorldTests
{
    private readonly TileWorld _world = new(2, 2, GameData.Materials);

    [Fact]
    public void KeepsTilesApartAcrossChunkBorders()
    {
        const int Edge = TileWorld.ChunkSize;
        TilePosition[] corner = [new(Edge - 1, Edge - 1), new(Edge, Edge - 1), new(Edge - 1, Edge), new(Edge, Edge)];
        for (var i = 0; i < corner.Length; i++)
        {
            _world[corner[i]] = GameData.Tile(("seawater", i + 1));
        }

        for (var i = 0; i < corner.Length; i++)
        {
            Assert.Equal(i + 1, _world[corner[i]].TotalMass());
        }
    }

    [Theory]
    [InlineData(-1, 0)]
    [InlineData(0, -1)]
    [InlineData(64, 0)]
    [InlineData(0, 64)]
    public void RejectsPositionsOutsideTheWorld(int x, int y)
    {
        var position = new TilePosition(x, y);

        Assert.False(_world.Contains(position));
        Assert.Throws<ArgumentOutOfRangeException>(() => _world[position]);
    }

    [Fact]
    public void ReportsEachChangedTileOnce()
    {
        var position = new TilePosition(3, 4);
        _world[position] = GameData.Tile(("oxygen", 1));
        _world[position] = GameData.Tile(("oxygen", 2));
        var changes = new List<TilePosition>();

        _world.TakeChanges(changes);
        Assert.Equal([position], changes);

        changes.Clear();
        _world.TakeChanges(changes);
        Assert.Empty(changes);
    }
}
