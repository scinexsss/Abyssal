using Abyssal.Simulation.World;
using Xunit;

namespace Abyssal.Simulation.Tests;

public class TilePressureTests
{
    private const float KilopascalsPerMeter = 1025 * 9.81f / 1000;
    private readonly TileWorld _world = new(1, 1, GameData.Materials);
    private readonly TilePressure _pressure;

    public TilePressureTests() => _pressure = new TilePressure(_world, 100, 293.15f);

    [Fact]
    public void LiquidPressureGrowsWithDepth()
    {
        FillWater(0, 0, 3, 10);

        Assert.Equal(100 + 0.5f * KilopascalsPerMeter, _pressure.At(new(1, 0))!.Value, 0.01f);
        Assert.Equal(100 + 9.5f * KilopascalsPerMeter, _pressure.At(new(1, 9))!.Value, 0.01f);
    }

    [Fact]
    public void ACaveOpenToTheSeaHasThePressureOfTheSea()
    {
        // A shaft at x = 0 joins a chamber whose own ceiling is solid.
        FillWater(0, 0, 1, 10);
        FillWater(1, 9, 5, 1);

        Assert.Equal(_pressure.At(new(0, 9))!.Value, _pressure.At(new(5, 9))!.Value, 0.01f);
    }

    [Fact]
    public void ASealedPoolCarriesOnlyTheGasAboveIt()
    {
        FillWater(0, 0, 3, 10);
        _world[new(10, 8)] = GameData.Tile(("oxygen", 1.3f));
        FillWater(10, 9, 1, 1);

        var gas = _pressure.At(new(10, 8))!.Value;
        Assert.Equal(gas + 0.5f * KilopascalsPerMeter, _pressure.At(new(10, 9))!.Value, 0.01f);
    }

    [Fact]
    public void UpdatesAfterAnEdit()
    {
        FillWater(0, 0, 1, 10);
        var joined = _pressure.At(new(0, 9))!.Value;

        Assert.True(_world.TryPlace(new(0, 4), GameData.Materials["basalt"], out _));

        Assert.True(_pressure.At(new(0, 9))!.Value < joined);
    }

    [Fact]
    public void GasFollowsTheIdealGasLaw()
    {
        // 41 moles in one cubic meter at 20 degrees Celsius is close to one atmosphere.
        _world[new(0, 0)] = GameData.Tile(("oxygen", 41 * 0.032f));

        Assert.Equal(99.93f, _pressure.At(new(0, 0))!.Value, 0.05f);
    }

    [Fact]
    public void SeparatesVacuumFromSolidRock()
    {
        Assert.Equal(0, _pressure.At(new(0, 0)));

        _world.TryPlace(new(0, 0), GameData.Materials["basalt"], out _);
        Assert.Null(_pressure.At(new(0, 0)));
    }

    private void FillWater(int left, int top, int width, int height)
    {
        for (var y = top; y < top + height; y++)
        {
            for (var x = left; x < left + width; x++)
            {
                _world[new(x, y)] = GameData.Tile(("seawater", 1025));
            }
        }
    }
}
