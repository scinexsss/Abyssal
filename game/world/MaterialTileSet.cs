using System;
using Abyssal.Simulation.World;
using Godot;

namespace Abyssal.World;

/// <summary>
/// Builds the tile set for every material. Each material is one atlas source whose id is the
/// material's index. A solid is painted by its shader material in <c>world/solids</c>, and one
/// without that file gets a plain surface in its own color, so new materials appear without new art.
/// Structural materials only collide here, because <see cref="HullView"/> draws them.
/// </summary>
public static class MaterialTileSet
{
    /// <summary>Number of heights at which a liquid can be drawn.</summary>
    public const int LiquidLevels = 8;

    private const int Size = WorldScale.PixelsPerTile;

    // There is one solid tile for each combination of the eight neighbors. Below them is a second set
    // that solid.gdshader fills to its corners with ink, so that nothing shows between two solids.
    private const int OutlineColumns = 16;
    private const int OutlineRows = 16;

    // Matches DISTANCE_RANGE in solid.gdshader.
    private const float DistanceRange = 16;

    private const float CornerRadius = 9;

    private const float LiquidOpacity = 0.28f;
    private const float LiquidSurfaceLight = 0.35f;
    private const int LiquidSurfaceHeight = 2;
    private const float GasOpacity = 0.06f;

    /// <summary>Neighbors that a solid tile has an outline toward.</summary>
    [Flags]
    public enum Outline
    {
        None = 0,
        Top = 1,
        TopRight = 2,
        Right = 4,
        BottomRight = 8,
        Bottom = 16,
        BottomLeft = 32,
        Left = 64,
        TopLeft = 128,
    }

    public static TileSet Create(MaterialCatalog materials)
    {
        var tileSet = new TileSet { TileSize = new Vector2I(Size, Size) };
        tileSet.AddPhysicsLayer();
        var outlines = ImageTexture.CreateFromImage(DrawOutlines());
        foreach (var material in materials.All)
        {
            var color = Color.FromHtml(material.Color);
            switch (material.Phase)
            {
                case MaterialPhase.Solid when material.IsStructural:
                    AddCollision(AddSource(tileSet, material, ImageTexture.CreateFromImage(CreateImage(1, 1))));
                    break;
                case MaterialPhase.Solid:
                    AddSolid(tileSet, material, outlines);
                    break;
                case MaterialPhase.Liquid:
                    AddSource(tileSet, material, ImageTexture.CreateFromImage(DrawLiquid(color)));
                    break;
                case MaterialPhase.Gas:
                    AddSource(tileSet, material, ImageTexture.CreateFromImage(DrawGas(color)));
                    break;
                default:
                    throw new ArgumentOutOfRangeException(nameof(materials), material.Phase, "Unknown phase.");
            }
        }

        return tileSet;
    }

    /// <param name="outline">The sides to draw an outline on.</param>
    /// <param name="isOpen">Whether any of those sides faces open space, which shows past rounded corners.</param>
    public static Vector2I SolidTile(Outline outline, bool isOpen) =>
        new((int)outline % OutlineColumns, (int)outline / OutlineColumns + (isOpen ? 0 : OutlineRows));

    /// <summary>The tile for a liquid that fills the given share of its tile, above 0 and up to 1.</summary>
    public static Vector2I LiquidTile(float fraction) =>
        new(Mathf.Clamp(Mathf.CeilToInt(fraction * LiquidLevels - 0.01f), 1, LiquidLevels) - 1, 0);

    public static Vector2I GasTile => Vector2I.Zero;

    /// <summary>The invisible tile that structural materials collide with.</summary>
    public static Vector2I StructuralTile => Vector2I.Zero;

    private static TileSetAtlasSource AddSource(TileSet tileSet, TileMaterial material, Texture2D texture)
    {
        var source = new TileSetAtlasSource
        {
            Texture = texture,
            TextureRegionSize = new Vector2I(Size, Size),
        };
        tileSet.AddSource(source, material.Index);

        var grid = source.GetAtlasGridSize();
        for (var y = 0; y < grid.Y; y++)
        {
            for (var x = 0; x < grid.X; x++)
            {
                source.CreateTile(new Vector2I(x, y));
            }
        }

        return source;
    }

    private static void AddSolid(TileSet tileSet, TileMaterial material, Texture2D outlines)
    {
        var source = AddSource(tileSet, material, outlines);
        AddCollision(source);
        var surface = LoadSurface(material);
        for (var i = 0; i < source.GetTilesCount(); i++)
        {
            source.GetTileData(source.GetTileId(i), 0).Material = surface;
        }
    }

    /// <summary>Makes every tile of a source solid to its edges.</summary>
    private static void AddCollision(TileSetAtlasSource source)
    {
        const float Half = Size / 2f;
        Vector2[] square = [new(-Half, -Half), new(Half, -Half), new(Half, Half), new(-Half, Half)];
        for (var i = 0; i < source.GetTilesCount(); i++)
        {
            var data = source.GetTileData(source.GetTileId(i), 0);
            data.AddCollisionPolygon(0);
            data.SetCollisionPolygonPoints(0, 0, square);
        }
    }

    /// <summary>Loose sediment with the look of a solid that has settled.</summary>
    public static ShaderMaterial SedimentOf(TileMaterial material)
    {
        var sediment = (ShaderMaterial)LoadSurface(material).Duplicate();
        sediment.Shader = GD.Load<Shader>("res://world/sediment.gdshader");
        return sediment;
    }

    private static ShaderMaterial LoadSurface(TileMaterial material)
    {
        var path = $"res://world/solids/{material.Id}.tres";
        if (ResourceLoader.Exists(path))
        {
            return GD.Load<ShaderMaterial>(path);
        }

        var pixel = Image.CreateEmpty(1, 1, false, Image.Format.Rgba8);
        pixel.Fill(Color.FromHtml(material.Color));
        var plain = new ShaderMaterial { Shader = GD.Load<Shader>("res://world/solid.gdshader") };
        plain.SetShaderParameter("surface", ImageTexture.CreateFromImage(pixel));
        return plain;
    }

    /// <summary>Stores, for each pixel of each combination, how far it is from the nearest outline.</summary>
    private static Image DrawOutlines()
    {
        const int Width = OutlineColumns * Size;
        const int Height = 2 * OutlineRows * Size;
        var pixels = new byte[Width * Height];
        for (var y = 0; y < Height; y++)
        {
            for (var x = 0; x < Width; x++)
            {
                var outline = (Outline)(y / Size % OutlineRows * OutlineColumns + x / Size);
                var distance = DistanceToOutline(outline, x % Size + 0.5f, y % Size + 0.5f);
                pixels[y * Width + x] = (byte)(Mathf.Clamp(distance / DistanceRange, 0, 1) * byte.MaxValue);
            }
        }

        return Image.CreateFromData(Width, Height, false, Image.Format.R8, pixels);
    }

    private static float DistanceToOutline(Outline outline, float x, float y)
    {
        var top = outline.HasFlag(Outline.Top) ? y : Size;
        var bottom = outline.HasFlag(Outline.Bottom) ? Size - y : Size;
        var left = outline.HasFlag(Outline.Left) ? x : Size;
        var right = outline.HasFlag(Outline.Right) ? Size - x : Size;

        // Where two outlined sides meet, the corner is rounded off.
        var horizontal = Mathf.Min(left, right);
        var vertical = Mathf.Min(top, bottom);
        var distance = horizontal < CornerRadius && vertical < CornerRadius
            ? CornerRadius - new Vector2(CornerRadius - horizontal, CornerRadius - vertical).Length()
            : Mathf.Min(horizontal, vertical);

        AddCorner(Outline.TopLeft, x, y);
        AddCorner(Outline.TopRight, Size - x, y);
        AddCorner(Outline.BottomLeft, x, Size - y);
        AddCorner(Outline.BottomRight, Size - x, Size - y);
        return distance;

        void AddCorner(Outline corner, float dx, float dy)
        {
            if (outline.HasFlag(corner))
            {
                distance = Mathf.Min(distance, new Vector2(dx, dy).Length());
            }
        }
    }

    private static Image DrawLiquid(Color color)
    {
        var image = CreateImage(LiquidLevels, 1);
        for (var level = 1; level <= LiquidLevels; level++)
        {
            var height = Size * level / LiquidLevels;
            var left = (level - 1) * Size;
            image.FillRect(new Rect2I(left, Size - height, Size, height), new Color(color, LiquidOpacity));
            if (level < LiquidLevels)
            {
                var surface = new Color(color.Lightened(LiquidSurfaceLight), LiquidOpacity);
                image.FillRect(new Rect2I(left, Size - height, Size, LiquidSurfaceHeight), surface);
            }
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
