using System;
using Abyssal.Simulation.World;
using Godot;

namespace Abyssal.World;

/// <summary>
/// Builds stand-in tile graphics from each material's color, so that a material added to the data
/// file appears without new art. Each material is one atlas source whose id is the material's index.
/// </summary>
public static class MaterialTileSet
{
    /// <summary>Number of heights at which a liquid can be drawn.</summary>
    public const int LiquidLevels = 8;

    /// <summary>Number of textures that solids alternate between, so that the pattern does not repeat.</summary>
    public const int SolidVariants = 4;

    private const int Size = WorldScale.PixelsPerTile;
    private const int EdgeCombinations = 16;
    private const int EdgeWidth = 3;
    private const float EdgeShade = 0.45f;
    private const int GrainSize = 4;
    private const int GrainsPerSide = Size / GrainSize;
    private const float GrainContrast = 0.14f;
    private const float GasOpacity = 0.3f;

    /// <summary>Sides of a solid tile that face open space. They are drawn with a dark edge.</summary>
    [Flags]
    public enum Edges
    {
        None = 0,
        Top = 1,
        Right = 2,
        Bottom = 4,
        Left = 8,
    }

    public static TileSet Create(MaterialCatalog materials)
    {
        var tileSet = new TileSet { TileSize = new Vector2I(Size, Size) };
        tileSet.AddPhysicsLayer();
        foreach (var material in materials.All)
        {
            var color = Color.FromHtml(material.Color);
            var image = material.Phase switch
            {
                MaterialPhase.Solid => DrawSolid(color, material.Index),
                MaterialPhase.Liquid => DrawLiquid(color),
                MaterialPhase.Gas => DrawGas(color),
                _ => throw new ArgumentOutOfRangeException(nameof(materials), material.Phase, "Unknown phase."),
            };
            AddSource(tileSet, material, image);
        }

        return tileSet;
    }

    public static Vector2I SolidTile(Edges edges, int variant) => new((int)edges, variant);

    /// <summary>The tile for a liquid that fills the given share of its tile, above 0 and up to 1.</summary>
    public static Vector2I LiquidTile(float fraction) =>
        new(Mathf.Clamp(Mathf.CeilToInt(fraction * LiquidLevels - 0.01f), 1, LiquidLevels) - 1, 0);

    public static Vector2I GasTile => Vector2I.Zero;

    private static void AddSource(TileSet tileSet, TileMaterial material, Image image)
    {
        var source = new TileSetAtlasSource
        {
            Texture = ImageTexture.CreateFromImage(image),
            TextureRegionSize = new Vector2I(Size, Size),
        };
        tileSet.AddSource(source, material.Index);

        const float Half = Size / 2f;
        Vector2[] square = [new(-Half, -Half), new(Half, -Half), new(Half, Half), new(-Half, Half)];
        var grid = source.GetAtlasGridSize();
        for (var y = 0; y < grid.Y; y++)
        {
            for (var x = 0; x < grid.X; x++)
            {
                var tile = new Vector2I(x, y);
                source.CreateTile(tile);
                if (material.Phase == MaterialPhase.Solid)
                {
                    var data = source.GetTileData(tile, 0);
                    data.AddCollisionPolygon(0);
                    data.SetCollisionPolygonPoints(0, 0, square);
                }
            }
        }
    }

    private static Image DrawSolid(Color color, int seed)
    {
        var random = new Random(seed);
        var image = CreateImage(EdgeCombinations, SolidVariants);
        for (var variant = 0; variant < SolidVariants; variant++)
        {
            var grains = new float[GrainsPerSide, GrainsPerSide];
            for (var i = 0; i < grains.Length; i++)
            {
                grains[i % GrainsPerSide, i / GrainsPerSide] = random.NextSingle() * GrainContrast;
            }

            for (var edges = 0; edges < EdgeCombinations; edges++)
            {
                for (var y = 0; y < Size; y++)
                {
                    for (var x = 0; x < Size; x++)
                    {
                        var shade = IsOnEdge((Edges)edges, x, y) ? EdgeShade : grains[x / GrainSize, y / GrainSize];
                        image.SetPixel(edges * Size + x, variant * Size + y, color.Darkened(shade));
                    }
                }
            }
        }

        return image;
    }

    private static bool IsOnEdge(Edges edges, int x, int y) =>
        (edges.HasFlag(Edges.Top) && y < EdgeWidth)
        || (edges.HasFlag(Edges.Right) && x >= Size - EdgeWidth)
        || (edges.HasFlag(Edges.Bottom) && y >= Size - EdgeWidth)
        || (edges.HasFlag(Edges.Left) && x < EdgeWidth);

    private static Image DrawLiquid(Color color)
    {
        var image = CreateImage(LiquidLevels, 1);
        for (var level = 1; level <= LiquidLevels; level++)
        {
            var height = Size * level / LiquidLevels;
            image.FillRect(new Rect2I((level - 1) * Size, Size - height, Size, height), color);
        }

        return image;
    }

    private static Image DrawGas(Color color)
    {
        var image = CreateImage(1, 1);
        image.Fill(new Color(color, GasOpacity));
        return image;
    }

    private static Image CreateImage(int columns, int rows) =>
        Image.CreateEmpty(columns * Size, rows * Size, false, Image.Format.Rgba8);
}
