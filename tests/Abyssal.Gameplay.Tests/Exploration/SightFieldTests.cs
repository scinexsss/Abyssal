using System.Numerics;
using Abyssal.Gameplay.Exploration;
using Xunit;

namespace Abyssal.Gameplay.Tests.Exploration;

public class SightFieldTests
{
    [Fact]
    public void SeesEverythingInTheOpenWhateverTheDistance()
    {
        var sight = Look(new string('.', 80), new string('.', 79) + "@", new string('.', 80));

        Assert.Equal(1, sight[0, 0]);
        Assert.Equal(1, sight[0, 1]);
        Assert.Equal(1, sight[0, 2]);
    }

    [Fact]
    public void WallHidesTheRoomBehindItButShowsItself()
    {
        var sight = Look(
            "..#...",
            "@.#...",
            "..#...");

        Assert.Equal(1, sight[2, 1]);
        for (var y = 0; y < 3; y++)
        {
            Assert.Equal(0, sight[3, y]);
            Assert.Equal(0, sight[5, y]);
        }
    }

    [Fact]
    public void SeesThroughAnOpeningButNotAroundItsCorners()
    {
        var sight = Look(
            "...#....",
            "...#....",
            "...#....",
            "@.......",
            "...#....");

        Assert.Equal(1, sight[7, 3]);
        Assert.Equal(0, sight[4, 0]);
    }

    [Fact]
    public void SeesALongFloorButNotDeepIntoIt()
    {
        var floor = new string('#', 40);
        var sight = Look("@" + new string('.', 39), new string('.', 40), floor, floor, floor, floor);

        Assert.Equal(1, sight[39, 2]);
        Assert.InRange(sight[39, 3], 0.1f, 0.9f);
        Assert.Equal(0, sight[39, 4]);
    }

    [Fact]
    public void LookingAgainForgetsWhatCanNoLongerBeSeen()
    {
        var sight = Look("@...");
        sight.SetBlocked(1, 0, true);
        sight.LookFrom(new Vector2(0.5f));
        sight.ShowSurfaces();

        Assert.Equal(1, sight[1, 0]);
        Assert.Equal(0, sight[2, 0]);
    }

    [Fact]
    public void SomeoneInsideABlockSeesAroundThemselves()
    {
        var sight = Look("#@#.");
        sight.SetBlocked(1, 0, true);
        sight.LookFrom(new Vector2(1.5f, 0.5f));
        sight.ShowSurfaces();

        Assert.Equal(1, sight[1, 0]);
        Assert.InRange(sight[2, 0], 0.1f, 0.9f);
        Assert.Equal(0, sight[3, 0]);
    }

    [Fact]
    public void RememberedTilesShowTheSurfacesBesideThem()
    {
        var sight = Look("@#.#");
        sight.Raise(2, 0, 1);
        sight.ShowSurfaces();

        Assert.Equal(1, sight[2, 0]);
        Assert.Equal(1, sight[3, 0]);
    }

    /// <summary>Looks around from the middle of the tile marked @. Tiles marked # are blocked.</summary>
    private static SightField Look(params string[] rows)
    {
        var sight = new SightField(rows[0].Length, rows.Length);
        var eye = Vector2.Zero;
        for (var y = 0; y < rows.Length; y++)
        {
            for (var x = 0; x < rows[y].Length; x++)
            {
                sight.SetBlocked(x, y, rows[y][x] == '#');
                if (rows[y][x] == '@')
                {
                    eye = new Vector2(x + 0.5f, y + 0.5f);
                }
            }
        }

        sight.LookFrom(eye);
        sight.ShowSurfaces();
        return sight;
    }
}
