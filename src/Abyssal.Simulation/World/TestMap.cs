using System;
using Abyssal.Simulation.Data;

namespace Abyssal.Simulation.World;

/// <summary>
/// Settings for the underwater test map, and the generator that builds it. The same settings always
/// give the same map.
/// </summary>
public sealed record TestMap
{
    // Pressure of the air at sea level, in kilopascals.
    private const float SeaLevelPressure = 101.325f;

    public required int Seed { get; init; }
    public required int WidthInChunks { get; init; }
    public required int HeightInChunks { get; init; }

    /// <summary>How far the top row is below the surface of the sea.</summary>
    public required float DepthAtTopMeters { get; init; }

    public required float TemperatureKelvin { get; init; }

    /// <summary>The liquid that fills the open sea and the gaps in the seabed.</summary>
    public required string Ocean { get; init; }

    /// <summary>Average row of the seabed.</summary>
    public required int SeabedRow { get; init; }

    /// <summary>Most rows that the seabed rises or falls from its average.</summary>
    public required int SeabedVariation { get; init; }

    /// <summary>Tiles between neighboring high and low points of the seabed.</summary>
    public required int HillWidth { get; init; }

    /// <summary>Layers from the seabed down. Bedrock fills everything below them.</summary>
    public required Layer[] Layers { get; init; }

    public required string Bedrock { get; init; }

    public required PocketGroup[] Pockets { get; init; }

    public static TestMap Load() =>
        DataFile.Parse<TestMap>(DataFile.ReadEmbedded(typeof(TestMap).Assembly, "test_map.json"));

    /// <summary>Pressure, in kilopascals, at the top of the map.</summary>
    public float PressureAtTop(MaterialCatalog materials) =>
        SeaLevelPressure + TilePressure.Weight(materials[Ocean].Density, DepthAtTopMeters);

    public TileWorld Generate(MaterialCatalog materials)
    {
        var random = new Random(Seed);
        var world = new TileWorld(WidthInChunks, HeightInChunks, materials);
        var seabed = CreateSeabed(random, world.Width);
        FillGround(world, seabed);
        foreach (var group in Pockets)
        {
            CarvePockets(world, seabed, group, random);
        }

        return world;
    }

    private int[] CreateSeabed(Random random, int width)
    {
        var points = new float[width / HillWidth + 2];
        for (var i = 0; i < points.Length; i++)
        {
            points[i] = random.NextSingle() * 2 - 1;
        }

        var rows = new int[width];
        for (var x = 0; x < width; x++)
        {
            var (point, offset) = Math.DivRem(x, HillWidth);
            var t = (float)offset / HillWidth;
            var eased = t * t * (3 - 2 * t);
            var height = points[point] + (points[point + 1] - points[point]) * eased;
            rows[x] = SeabedRow + (int)MathF.Round(height * SeabedVariation);
        }

        return rows;
    }

    private void FillGround(TileWorld world, int[] seabed)
    {
        var ocean = world.Materials[Ocean];
        var water = default(TileContents);
        water.TryAdd(ocean, ocean.Density);

        for (var y = 0; y < world.Height; y++)
        {
            for (var x = 0; x < world.Width; x++)
            {
                var position = new TilePosition(x, y);
                world[position] = water;
                if (y >= seabed[x])
                {
                    world.TryPlace(position, world.Materials[GroundAt(y - seabed[x])], out _);
                }
            }
        }
    }

    private string GroundAt(int depth)
    {
        foreach (var layer in Layers)
        {
            if (depth < layer.Thickness)
            {
                return layer.Material;
            }

            depth -= layer.Thickness;
        }

        return Bedrock;
    }

    private static void CarvePockets(TileWorld world, int[] seabed, PocketGroup group, Random random)
    {
        var contents = default(TileContents);
        foreach (var part in group.Contents)
        {
            contents.TryAdd(world.Materials[part.Material], part.Kilograms);
        }

        for (var i = 0; i < group.Count; i++)
        {
            var radius = random.Next(group.MinRadius, group.MaxRadius + 1);
            var centerX = random.Next(radius, world.Width - radius);

            // Leaves a roof of at least one tile at the center and a floor at the bottom of the world.
            var highest = seabed[centerX] + radius + 2;
            var lowest = Math.Max(highest + 1, Math.Min(highest + group.DepthRange, world.Height - radius - 1));
            var centerY = random.Next(highest, lowest);
            Carve(world, seabed, new TilePosition(centerX, centerY), radius, contents);
        }
    }

    /// <summary>Hollows out a wide oval, but never the tile at the seabed itself.</summary>
    private static void Carve(TileWorld world, int[] seabed, TilePosition center, int radius, in TileContents contents)
    {
        const int Stretch = 2;
        for (var y = center.Y - radius; y <= center.Y + radius; y++)
        {
            for (var x = center.X - radius * Stretch; x <= center.X + radius * Stretch; x++)
            {
                var position = new TilePosition(x, y);
                var dx = (float)(x - center.X) / Stretch;
                var dy = y - center.Y;
                if (world.Contains(position) && y > seabed[x] && dx * dx + dy * dy <= radius * radius)
                {
                    world[position] = contents;
                }
            }
        }
    }

    public sealed record Layer
    {
        public required string Material { get; init; }
        public required int Thickness { get; init; }
    }

    public sealed record PocketGroup
    {
        public required int Count { get; init; }
        public required int MinRadius { get; init; }
        public required int MaxRadius { get; init; }

        /// <summary>Most rows between the shallowest place a pocket fits and where it is put.</summary>
        public required int DepthRange { get; init; }

        public required Part[] Contents { get; init; }
    }

    public sealed record Part
    {
        public required string Material { get; init; }
        public required float Kilograms { get; init; }
    }
}
