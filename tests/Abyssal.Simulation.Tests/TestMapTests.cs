using Abyssal.Simulation.World;
using Xunit;

namespace Abyssal.Simulation.Tests;

public class TestMapTests
{
    [Fact]
    public void TheSameSeedGivesTheSameMap()
    {
        var first = GameData.TestMap.Generate(GameData.Materials);
        var second = GameData.TestMap.Generate(GameData.Materials);
        var other = (GameData.TestMap with { Seed = GameData.TestMap.Seed + 1 }).Generate(GameData.Materials);

        Assert.Equal(0, Differences(first, second));
        Assert.NotEqual(0, Differences(first, other));
    }

    [Fact]
    public void HasSeaGroundAndBreathablePockets()
    {
        var world = GameData.TestMap.Generate(GameData.Materials);
        int sea = 0, mixed = 0, gas = 0;
        for (var y = 0; y < world.Height; y++)
        {
            for (var x = 0; x < world.Width; x++)
            {
                var tile = world[new(x, y)];
                var solid = tile.FractionOf(MaterialPhase.Solid, world.Materials);
                var liquid = tile.FractionOf(MaterialPhase.Liquid, world.Materials);
                Assert.InRange(solid + liquid, 0, 1.0001f);
                sea += solid == 0 && liquid > 0 ? 1 : 0;
                mixed += solid > 0 && liquid > 0 ? 1 : 0;
                gas += tile.MassOf(world.Materials["oxygen"]) > 0 ? 1 : 0;
            }
        }

        Assert.True(sea > 0 && mixed > 0 && gas > 0, $"sea {sea}, mixed {mixed}, gas {gas}");
    }

    private static int Differences(TileWorld a, TileWorld b)
    {
        var differences = 0;
        for (var y = 0; y < a.Height; y++)
        {
            for (var x = 0; x < a.Width; x++)
            {
                var position = new TilePosition(x, y);
                differences += Matches(a[position], b[position]) ? 0 : 1;
            }
        }

        return differences;
    }

    private static bool Matches(TileContents a, TileContents b)
    {
        if (a.Count != b.Count)
        {
            return false;
        }

        for (var i = 0; i < a.Count; i++)
        {
            if (a[i] != b[i])
            {
                return false;
            }
        }

        return true;
    }
}
