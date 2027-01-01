using System.Collections.Generic;
using System.Linq;
using Abyssal.Gameplay.Base;
using Abyssal.Simulation.World;
using Xunit;

namespace Abyssal.Gameplay.Tests.Base;

public class FoundationsTests
{
    private const int HullRow = 10;
    private const int GroundRow = 18;

    private static readonly FoundationSettings Settings =
        new(Spacing: 10, FootingWidth: 3, EndInset: 2, Reach: 20, Embedment: 2, FootingDepth: 3, BraceSpan: 3);

    private readonly TileWorld _world = new(2, 2, MaterialCatalog.Load());
    private readonly Foundations _foundations;

    /// <summary>A hull over columns 5 to 31, above level ground that fills the rest of the world.</summary>
    public FoundationsTests()
    {
        for (var x = 0; x < _world.Width; x++)
        {
            for (var y = GroundRow; y < _world.Height; y++)
            {
                Place(x, y, "dirt");
            }
        }

        for (var x = 5; x <= 31; x++)
        {
            Place(x, HullRow, "steel");
        }

        _foundations = new Foundations(Settings, _world, _ => false);
        Update();
    }

    [Fact]
    public void AStretchStandsOnSupportsAtItsEndsAndInFixedColumnsBetween()
    {
        // Column 10 would crowd the first support and column 30 the last.
        Assert.Equal([7, 20, 29], _foundations.Supports.Select(support => support.Top.X));
        Assert.All(_foundations.Supports, support => Assert.Equal(GroundRow, support.GroundRow));
        Assert.All(_foundations.Supports, support => Assert.Equal(GroundRow + 1, support.PileRow));
    }

    [Fact]
    public void DiggingUnderASupportMakesItLonger()
    {
        Dig(7, GroundRow);
        Dig(7, GroundRow + 1);
        Update();

        Assert.Equal(GroundRow + 2, At(7).GroundRow);
    }

    [Fact]
    public void AFootingReachesDownASlopeButNotDownACliff()
    {
        Dig(6, GroundRow);
        for (var y = GroundRow; y < GroundRow + 9; y++)
        {
            Dig(30, y);
        }

        Update();

        Assert.Equal(GroundRow + 1, At(7).FootingRow);
        Assert.Equal(GroundRow + Settings.FootingDepth, At(29).FootingRow);
    }

    [Fact]
    public void AThinLedgeDoesNotCarryASupport()
    {
        Dig(7, GroundRow + 1);
        Update();

        Assert.Equal(GroundRow + 2, At(7).GroundRow);
    }

    [Fact]
    public void ASupportWithoutGroundInReachIsReported()
    {
        for (var y = GroundRow; y < _world.Height; y++)
        {
            Dig(7, y);
        }

        Update();

        Assert.False(At(7).IsGrounded);
        Assert.DoesNotContain(_foundations.Braces, brace => brace.Left.Top.X == 7);
    }

    [Fact]
    public void NeighborsAreBracedUnlessSomethingIsBetweenThem()
    {
        var before = _foundations.Braces.Count;
        for (var y = HullRow + 1; y < GroundRow; y++)
        {
            Place(9, y, "dirt");
        }

        Update();

        Assert.Equal(2, before);
        Assert.DoesNotContain(_foundations.Braces, brace => brace.Left.Top.X == 7);
    }

    [Fact]
    public void RemovingTheHullRemovesItsSupports()
    {
        for (var x = 5; x <= 31; x++)
        {
            Dig(x, HullRow);
        }

        Update();

        Assert.Empty(_foundations.Supports);
    }

    [Fact]
    public void SupportsDoNotCrowdEachOther()
    {
        Place(8, HullRow - 4, "steel");
        Dig(8, HullRow);
        Update();

        var columns = _foundations.Supports.Select(support => support.Top.X).Order().ToArray();
        Assert.All(columns.Zip(columns.Skip(1)), pair => Assert.True(pair.Second - pair.First >= Settings.FootingWidth));
    }

    [Fact]
    public void NothingStandsInARoomOrOnOtherStructure()
    {
        for (var x = 5; x <= 31; x++)
        {
            Place(x, HullRow + 4, "steel");
        }

        Update();

        Assert.All(_foundations.Supports, support => Assert.Equal(HullRow + 4, support.Top.Y));

        var overRooms = new Foundations(Settings, _world, tile => tile.Y == HullRow + 5);
        overRooms.Update(AllTiles());
        Assert.Empty(overRooms.Supports);
    }

    [Fact]
    public void TheStartingBaseStandsOnTheGroundEverywhere()
    {
        var site = new BaseSite();
        var foundations = new Foundations(FoundationSettings.Load(), site.World, site.Base.IsInside);
        foundations.Update(new TileArea(0, 0, site.World.Width, site.World.Height).Tiles());

        Assert.NotEmpty(foundations.Supports);
        Assert.All(foundations.Supports, support => Assert.True(support.IsGrounded));
    }

    private Support At(int x) => _foundations.Supports.Single(support => support.Top.X == x);

    private IEnumerable<TilePosition> AllTiles() => new TileArea(0, 0, _world.Width, _world.Height).Tiles();

    private void Update()
    {
        var changes = new List<TilePosition>();
        _world.TakeChanges(changes);
        _foundations.Update(changes);
    }

    private void Place(int x, int y, string material) => _world.TryPlace(new(x, y), _world.Materials[material], out _);

    private void Dig(int x, int y) => _world.TryDig(new(x, y), out _);
}
