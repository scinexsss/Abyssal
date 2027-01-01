using System;
using System.IO;
using System.Linq;
using Abyssal.Simulation.Data;
using Abyssal.Simulation.World;

namespace Abyssal.Gameplay.Base;

/// <summary>
/// The plan of a base, drawn as rows of characters, and the code that builds it in a world. Positions
/// count from the top left of the plan. The starting base is in starting_base.json.
/// </summary>
public sealed record BaseLayout
{
    private const char HullTile = '#';
    private const char LampTile = '*';
    private const char AirTile = '.';
    private const char SeaTile = '~';

    /// <summary>The solid that the walls are made of.</summary>
    public required string Hull { get; init; }

    /// <summary>The solid that is set into the hull to light the rooms.</summary>
    public required string Lamp { get; init; }

    /// <summary>The gas that people breathe.</summary>
    public required string Oxygen { get; init; }

    /// <summary>What each tile of air holds.</summary>
    public required AirPart[] Air { get; init; }

    /// <summary>Fewest rows of open water between the base and the ground under it.</summary>
    public required int GroundClearance { get; init; }

    /// <summary>Fewest columns between the base and the sides of the world.</summary>
    public required int EdgeMargin { get; init; }

    /// <summary>The way between the deck outside and the ground, which people in heavy suits cannot jump up to.</summary>
    public required GroundLadderPlan GroundLadder { get; init; }

    /// <summary>'#' is hull, '*' is a lamp in the hull, '.' is air and '~' is sea.</summary>
    public required string[] Rows { get; init; }

    public required FixturePlan[] Fixtures { get; init; }

    /// <summary>What decorates the outside. It may reach past the plan on every side.</summary>
    public required DecorationPlan[] Decorations { get; init; }

    public required WaterLockPlan WaterLock { get; init; }
    public required TilePosition PlayerStart { get; init; }

    private int Width => Rows[0].Length;

    public static BaseLayout Load() => Parse(DataFile.ReadEmbedded(typeof(BaseLayout).Assembly, "starting_base.json"));

    public static BaseLayout Parse(string json) => DataFile.Parse<BaseLayout>(json);

    /// <summary>Builds the base above the flattest stretch of seabed it fits over.</summary>
    /// <param name="world">The world to build in.</param>
    /// <param name="ocean">The liquid around the base, which also fills its water lock.</param>
    /// <param name="catalog">The kinds of fixtures the plan refers to.</param>
    /// <param name="decorations">The kinds of decorations it refers to.</param>
    public ResearchBase Build(
        TileWorld world, TileMaterial ocean, FixtureCatalog catalog, DecorationCatalog decorations)
    {
        Validate(catalog);
        ValidateDecorations(catalog, decorations);
        var origin = FindSite(world);
        BuildTiles(world, ocean, origin);

        var plan = WaterLock;
        var waterLock = new WaterLock(
            world,
            ocean,
            plan.Chamber.Offset(origin),
            plan.InnerHatch.Offset(origin),
            plan.OuterHatch.Offset(origin),
            plan.CycleSeconds);

        // The lock looks after its own air. An open hatch belongs to the room beside it.
        var roomTiles = new TileArea(0, 0, Width, Rows.Length).Tiles()
            .Where(tile => At(tile) == AirTile && !plan.Chamber.Contains(tile))
            .Select(OnSite);
        return new ResearchBase(
            new TileArea(0, 0, Width, Rows.Length).Tiles().Where(tile => At(tile) != SeaTile).Select(OnSite),
            [
                .. Fixtures.Select(fixture => new Fixture(catalog[fixture.Fixture], fixture.Area(catalog).Offset(origin))),
                new Fixture(catalog[GroundLadder.Fixture], GroundLadderArea(world, origin)),
            ],
            waterLock,
            new BaseAir(world, world.Materials[Oxygen], roomTiles),
            new Base.Decorations(
                world,
                Decorations.Select(plan => new Decoration(decorations[plan.Decoration], plan.Area(decorations).Offset(origin)))),
            OnSite(PlayerStart));

        TilePosition OnSite(TilePosition tile) => new(tile.X + origin.X, tile.Y + origin.Y);
    }

    private TilePosition FindSite(TileWorld world)
    {
        var ground = Enumerable.Range(0, world.Width).Select(x => world.GroundRow(x)).ToArray();
        TilePosition? best = null;
        var smallestDrop = int.MaxValue;
        for (var x = EdgeMargin; x + Width + EdgeMargin <= world.Width; x++)
        {
            var under = ground.AsSpan(x, Width);
            int highest = int.MaxValue, lowest = int.MinValue;
            foreach (var row in under)
            {
                highest = Math.Min(highest, row);
                lowest = Math.Max(lowest, row);
            }

            var top = highest - GroundClearance - Rows.Length;
            if (top >= 0 && lowest - highest < smallestDrop)
            {
                smallestDrop = lowest - highest;
                best = new TilePosition(x, top);
            }
        }

        return best ?? throw new InvalidOperationException("The world has no room for the base.");
    }

    private void BuildTiles(TileWorld world, TileMaterial ocean, TilePosition origin)
    {
        var sea = default(TileContents);
        sea.TryAdd(ocean, ocean.Density);
        var air = default(TileContents);
        foreach (var part in Air)
        {
            air.TryAdd(world.Materials[part.Material], part.Kilograms);
        }

        for (var y = 0; y < Rows.Length; y++)
        {
            for (var x = 0; x < Width; x++)
            {
                var tile = new TilePosition(origin.X + x, origin.Y + y);
                world[tile] = Rows[y][x] == AirTile ? air : sea;
                if (IsSolid(Rows[y][x]))
                {
                    world.TryPlace(tile, world.Materials[Rows[y][x] == LampTile ? Lamp : Hull], out _);
                }
            }
        }
    }

    /// <summary>From a little above the deck, through the opening in it, to the ground.</summary>
    private TileArea GroundLadderArea(TileWorld world, TilePosition origin)
    {
        var x = origin.X + GroundLadder.Column;
        var deck = origin.Y + Rows.Length - 1;
        var top = deck - GroundLadder.RowsAboveDeck;
        var ground = deck;
        while (ground < world.Height - 1 && world.SolidAt(new TilePosition(x, ground)) is null)
        {
            ground++;
        }

        return new TileArea(x, top, 1, ground - top);
    }

    private void Validate(FixtureCatalog catalog)
    {
        Require(Rows.Length > 0 && Width > 0, "The plan is empty.");
        foreach (var row in Rows)
        {
            Require(row.Length == Width, "Every row of the plan must have the same length.");
            Require(row.All(tile => tile is HullTile or LampTile or AirTile or SeaTile), $"The row '{row}' has an unknown character.");
        }

        Require(IsAll(new TileArea(PlayerStart.X, PlayerStart.Y, 1, 1), AirTile), "The player must start in air.");

        Require(
            IsAll(
                new TileArea(
                    GroundLadder.Column, Rows.Length - 1 - GroundLadder.RowsAboveDeck, 1, GroundLadder.RowsAboveDeck + 1),
                SeaTile),
            "The ground ladder must go through an opening in the deck, with sea above it.");
        Require(catalog[GroundLadder.Fixture].Climbable, "The ground ladder must be climbable.");

        Require(Air.Any(part => part.Material == Oxygen), "The air must have oxygen in it.");
        ValidateLock();
        for (var i = 0; i < Fixtures.Length; i++)
        {
            ValidateFixture(i, catalog);
        }
    }

    private void ValidateLock()
    {
        Require(WaterLock.CycleSeconds > 0, "The water lock's cycleSeconds must be above 0.");
        Require(IsAll(WaterLock.Chamber, AirTile), "The water lock's chamber must be all air.");
        Require(IsAll(WaterLock.InnerHatch, AirTile), "The water lock's inner hatch must be in air.");
        Require(IsAll(WaterLock.OuterHatch, SeaTile), "The water lock's outer hatch must be in the sea.");
    }

    private void ValidateFixture(int index, FixtureCatalog catalog)
    {
        var name = Fixtures[index].Fixture;
        var area = Fixtures[index].Area(catalog);
        Require(IsInside(area) && !area.Tiles().Any(tile => IsSolid(At(tile))), $"The {name} is in a wall.");
        Require(
            Fixtures.Skip(index + 1).All(other => !area.Overlaps(other.Area(catalog))),
            $"The {name} overlaps another fixture.");
        if (catalog[name].Placement == FixturePlacement.Floor)
        {
            var floor = new TileArea(area.X, area.Bottom, area.Width, 1);
            Require(IsInside(floor) && floor.Tiles().All(tile => IsSolid(At(tile))), $"The {name} has no floor under it.");
        }
    }

    private void ValidateDecorations(FixtureCatalog catalog, DecorationCatalog decorations)
    {
        for (var i = 0; i < Decorations.Length; i++)
        {
            var name = Decorations[i].Decoration;
            var area = Decorations[i].Area(decorations);
            var heldBy = decorations[name].HeldBy(area);
            Require(IsInside(heldBy) && heldBy.Tiles().All(tile => IsSolid(At(tile))), $"The {name} has nothing to hold it.");
            Require(
                area.Tiles().All(tile => !IsInside(new(tile.X, tile.Y, 1, 1)) || At(tile) == SeaTile),
                $"The {name} must be outside the base.");
            Require(
                Fixtures.All(fixture => !area.Overlaps(fixture.Area(catalog)))
                    && Decorations.Skip(i + 1).All(other => !area.Overlaps(other.Area(decorations))),
                $"The {name} overlaps something else.");
        }
    }

    private static bool IsSolid(char tile) => tile is HullTile or LampTile;

    private char At(TilePosition tile) => Rows[tile.Y][tile.X];

    private bool IsInside(TileArea area) =>
        area is { X: >= 0, Y: >= 0, Width: > 0, Height: > 0 } && area.Right <= Width && area.Bottom <= Rows.Length;

    private bool IsAll(TileArea area, char kind) => IsInside(area) && area.Tiles().All(tile => At(tile) == kind);

    private static void Require(bool valid, string message)
    {
        if (!valid)
        {
            throw new InvalidDataException(message);
        }
    }

    public sealed record AirPart
    {
        public required string Material { get; init; }
        public required float Kilograms { get; init; }
    }

    public sealed record FixturePlan
    {
        public required string Fixture { get; init; }
        public required int X { get; init; }
        public required int Y { get; init; }

        internal TileArea Area(FixtureCatalog catalog) => new(X, Y, catalog[Fixture].Width, catalog[Fixture].Height);
    }

    public sealed record DecorationPlan
    {
        public required string Decoration { get; init; }
        public required int X { get; init; }
        public required int Y { get; init; }

        internal TileArea Area(DecorationCatalog catalog) => new(X, Y, catalog[Decoration].Width, catalog[Decoration].Height);
    }

    /// <summary>A ladder that is as long as the site needs.</summary>
    public sealed record GroundLadderPlan
    {
        public required string Fixture { get; init; }
        public required int Column { get; init; }
        public required int RowsAboveDeck { get; init; }
    }

    public sealed record WaterLockPlan
    {
        public required TileArea Chamber { get; init; }
        public required TileArea InnerHatch { get; init; }
        public required TileArea OuterHatch { get; init; }

        /// <summary>Time to flood or drain the chamber.</summary>
        public required double CycleSeconds { get; init; }
    }
}
