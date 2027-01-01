using System.Collections.Generic;
using System.Linq;
using Abyssal.Gameplay.Base;
using Abyssal.Simulation.World;
using Xunit;

namespace Abyssal.Gameplay.Tests.Base;

public class DecorationsTests
{
    private readonly BaseSite _site = new();
    private readonly List<Decoration> _destroyed = [];

    public DecorationsTests()
    {
        _site.World.TakeChanges([]);
        Decorations.Destroyed += _destroyed.Add;
    }

    private Decorations Decorations => _site.Base.Decorations;

    [Fact]
    public void ThePlayerDestroysAWholePieceFromAnyOfItsTiles()
    {
        var dish = Find("dish_antenna");

        Assert.True(Decorations.TryDestroy(new(dish.Area.Right - 1, dish.Area.Y)));

        Assert.Equal([dish], _destroyed);
        Assert.DoesNotContain(dish, Decorations.All);
        Assert.False(Decorations.TryDestroy(new(dish.Area.X, dish.Area.Y)));
    }

    [Theory]
    [InlineData("roof_unit")]
    [InlineData("wall_pipes")]
    [InlineData("wall_box")]
    [InlineData("under_pipes")]
    public void APieceIsDestroyedWithTheHullThatHoldsIt(string id)
    {
        var piece = Find(id);
        var hull = piece.Definition.Mount switch
        {
            DecorationMount.Roof => new TilePosition(piece.Area.X, piece.Area.Bottom),
            DecorationMount.Underside => new TilePosition(piece.Area.X, piece.Area.Y - 1),
            DecorationMount.LeftWall => new TilePosition(piece.Area.Right, piece.Area.Y),
            _ => new TilePosition(piece.Area.X - 1, piece.Area.Y),
        };

        _site.World.TryDig(hull, out _);
        Update();

        Assert.Equal([piece], _destroyed);
    }

    [Fact]
    public void BuildingWhereAPieceIsDestroysIt()
    {
        var tanks = Find("tank_rack");

        _site.World.TryPlace(new(tanks.Area.X, tanks.Area.Y), _site.World.Materials["steel"], out _);
        Update();

        Assert.Equal([tanks], _destroyed);
    }

    [Fact]
    public void NothingHappensToThemWhileTheBaseRuns()
    {
        _site.Run(5);
        Update();

        Assert.Empty(_destroyed);
    }

    private Decoration Find(string id) => Decorations.All.First(piece => piece.Definition.Id == id);

    private void Update()
    {
        var changes = new List<TilePosition>();
        _site.World.TakeChanges(changes);
        Decorations.Update(changes);
    }
}
