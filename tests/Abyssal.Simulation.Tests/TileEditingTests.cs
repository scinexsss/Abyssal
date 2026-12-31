using Abyssal.Simulation.World;
using Xunit;

namespace Abyssal.Simulation.Tests;

public class TileEditingTests
{
    private static readonly TilePosition Position = new(5, 5);
    private readonly TileWorld _world = new(1, 1, GameData.Materials);

    [Fact]
    public void PlacingPushesOutOnlyTheLiquidThatDoesNotFit()
    {
        _world[Position] = GameData.Tile(("seawater", 1025));

        Assert.True(_world.TryPlace(Position, GameData.Materials["dirt"], out var displaced));

        Assert.Equal(0.72f, _world[Position].FractionOf(MaterialPhase.Solid, GameData.Materials), 4);
        Assert.Equal(0.28f, _world[Position].FractionOf(MaterialPhase.Liquid, GameData.Materials), 4);
        Assert.Equal(0.72f, displaced.FractionOf(MaterialPhase.Liquid, GameData.Materials), 4);
    }

    [Fact]
    public void PlacingKeepsLiquidThatFits()
    {
        _world[Position] = GameData.Tile(("seawater", 100));

        Assert.True(_world.TryPlace(Position, GameData.Materials["dirt"], out var displaced));

        Assert.Equal(100, _world[Position].MassOf(GameData.Materials["seawater"]));
        Assert.Equal(0, displaced.Count);
    }

    [Fact]
    public void PlacingKeepsTheGasPressure()
    {
        _world[Position] = GameData.Tile(("oxygen", 1.1f), ("carbon_dioxide", 0.25f));
        var pressure = new TilePressure(_world, 0, 293.15f);
        var before = pressure.At(Position)!.Value;

        Assert.True(_world.TryPlace(Position, GameData.Materials["sand"], out _));

        Assert.Equal(before, pressure.At(Position)!.Value, 0.01f);
    }

    [Theory]
    [InlineData("basalt")]
    [InlineData("dirt")]
    public void PlacingAndDiggingConserveMass(string solid)
    {
        var material = GameData.Materials[solid];
        _world[Position] = GameData.Tile(("seawater", 500), ("oxygen", 0.6f), ("carbon_dioxide", 0.1f));

        Assert.True(_world.TryPlace(Position, material, out var displaced));
        var blockMass = _world[Position].MassOf(material);
        foreach (var fluid in new[] { "seawater", "oxygen", "carbon_dioxide" })
        {
            var total = _world[Position].MassOf(GameData.Materials[fluid]) + displaced.MassOf(GameData.Materials[fluid]);
            Assert.Equal(fluid == "seawater" ? 500 : fluid == "oxygen" ? 0.6f : 0.1f, total, 0.001f);
        }

        var fluidMass = _world[Position].TotalMass() - blockMass;
        Assert.True(_world.TryDig(Position, out var removed));
        Assert.Equal(blockMass, removed.TotalMass());
        Assert.Equal(fluidMass, _world[Position].TotalMass(), 0.001f);
    }

    [Fact]
    public void RefusesToPlaceOnASolidOrDigWithoutOne()
    {
        Assert.False(_world.TryDig(Position, out _));
        Assert.True(_world.TryPlace(Position, GameData.Materials["sand"], out _));
        var revision = _world.Revision;

        Assert.False(_world.TryPlace(Position, GameData.Materials["dirt"], out _));
        Assert.Equal(revision, _world.Revision);
    }

    [Fact]
    public void RefusesToEditOutsideTheWorld()
    {
        var outside = new TilePosition(-1, 0);

        Assert.False(_world.TryPlace(outside, GameData.Materials["sand"], out _));
        Assert.False(_world.TryDig(outside, out _));
    }
}
