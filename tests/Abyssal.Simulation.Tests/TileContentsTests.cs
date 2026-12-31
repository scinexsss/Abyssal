using System;
using Abyssal.Simulation.World;
using Xunit;

namespace Abyssal.Simulation.Tests;

public class TileContentsTests
{
    [Fact]
    public void DerivesPercentagesFromMass()
    {
        var tile = GameData.Tile(("dirt", 0.72f * 2650), ("seawater", 0.2f * 1025), ("oxygen", 0.1f));

        Assert.Equal(0.72f, tile.FractionOf(MaterialPhase.Solid, GameData.Materials), 4);
        Assert.Equal(0.2f, tile.FractionOf(MaterialPhase.Liquid, GameData.Materials), 4);
        Assert.Equal(0.08f, tile.OpenFraction(GameData.Materials), 4);
    }

    [Fact]
    public void MergesTheSameMaterial()
    {
        var tile = GameData.Tile(("sand", 10), ("sand", 5));

        Assert.Equal(1, tile.Count);
        Assert.Equal(15, tile.MassOf(GameData.Materials["sand"]));
    }

    [Fact]
    public void RefusesAFifthMaterialUnchanged()
    {
        var tile = GameData.Tile(("sand", 1), ("dirt", 1), ("seawater", 1), ("oxygen", 1));

        Assert.False(tile.TryAdd(GameData.Materials["basalt"], 1));
        Assert.Equal(4, tile.TotalMass());
        Assert.True(tile.TryAdd(GameData.Materials["oxygen"], 1));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    [InlineData(float.NaN)]
    public void RejectsMassThatIsNotAboveZero(float kilograms) =>
        Assert.Throws<ArgumentOutOfRangeException>(() => GameData.Tile(("sand", kilograms)));
}
