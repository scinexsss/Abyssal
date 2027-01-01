using System;
using Abyssal.Lighting;
using Godot;

namespace Abyssal.World;

/// <summary>What lies past one side or corner of a structural tile.</summary>
public enum HullNeighbor
{
    /// <summary>More structure, which it joins without a seam.</summary>
    Joined,

    /// <summary>Open space with a wall behind it.</summary>
    Room,

    /// <summary>Open water, rock or anything else outside the base.</summary>
    Sea,
}

/// <summary>
/// Builds the tile sets that <see cref="HullView"/> draws with, from the sheets that art/drawing/structure.py
/// and art/drawing/walls.py draw. The layout here must match theirs.
/// </summary>
public static class HullTileSet
{
    /// <summary>Source of the pieces in the set that <see cref="CreatePieces"/> returns.</summary>
    public const int Pieces = 0;

    /// <summary>Source of the shadows in the set that <see cref="CreatePieces"/> returns.</summary>
    public const int Shadows = 1;

    /// <summary>Source of the trim in the set that <see cref="CreatePieces"/> returns.</summary>
    public const int Trim = 2;

    /// <summary>Scale of layers that use these sets. The art has more pixels than the world has units.</summary>
    public const float LayerScale = (float)WorldScale.PixelsPerTile / TilePixels;

    /// <summary>Number of looks that repeat along a straight wall or floor.</summary>
    public const int Variants = 8;

    /// <summary>The variant with nothing particular on it, for tiles that are not in a straight run.</summary>
    public const int PlainVariant = 3;

    /// <summary>Number of back wall panels that differ before they repeat.</summary>
    public const int WallColumns = 12;

    private const int TilePixels = 128;
    private const int QuarterPixels = TilePixels / 2;
    private const int Margin = 16;

    private const int BendColumn = 11;
    private const int PieceColumns = 14;
    private const int ClampSpacing = 4;

    private const int RoomCornerRow = 0;
    private const int LampRow = 1;
    private const int ClampRow = 3;
    private const int TrimRows = 5;
    private const int TrimPixels = 160;
    private const int WallRows = 3;

    private const int Corners = 4;
    private const int ShadowShapes = 8;
    private const float ShadowStrength = 0.62f;

    /// <summary>Quarters of tiles: structure, its trim and the shadow it casts.</summary>
    public static TileSet CreatePieces()
    {
        var tileSet = new TileSet { TileSize = Vector2I.One * QuarterPixels };
        var pieces = new TileSetAtlasSource
        {
            Texture = LoadGlowing("res://world/hull/pieces"),
            Margins = Vector2I.One * Margin,
            Separation = Vector2I.One * (2 * Margin),
            TextureRegionSize = tileSet.TileSize,
            UseTexturePadding = false,
        };
        AddTiles(pieces, PieceColumns, Corners * Variants);
        tileSet.AddSource(pieces, Pieces);

        // These are larger than a quarter, because they reach over what is around them.
        var trim = new TileSetAtlasSource
        {
            Texture = LoadGlowing("res://world/hull/trim"),
            TextureRegionSize = Vector2I.One * TrimPixels,
            UseTexturePadding = false,
        };
        AddTiles(trim, Corners, TrimRows);
        tileSet.AddSource(trim, Trim);

        var shadows = new TileSetAtlasSource
        {
            Texture = ImageTexture.CreateFromImage(DrawShadows()),
            TextureRegionSize = tileSet.TileSize,
        };
        AddTiles(shadows, ShadowShapes, Corners);
        tileSet.AddSource(shadows, Shadows);
        return tileSet;
    }

    /// <summary>Whole tiles of the panels behind rooms.</summary>
    public static TileSet CreateWalls()
    {
        var tileSet = new TileSet { TileSize = Vector2I.One * TilePixels };
        var walls = new TileSetAtlasSource
        {
            Texture = LitTexture.Load("res://world/hull/walls"),
            Margins = Vector2I.One * Margin,
            TextureRegionSize = tileSet.TileSize,
            UseTexturePadding = false,
        };
        AddTiles(walls, WallColumns, WallRows);
        tileSet.AddSource(walls);
        return tileSet;
    }

    /// <param name="corner">The quarter: 0 top left, 1 top right, 2 bottom left, 3 bottom right.</param>
    /// <param name="side">What is to the left or right of the quarter.</param>
    /// <param name="end">What is above or below it.</param>
    /// <param name="past">What is past its corner.</param>
    /// <param name="variant">Which of the looks that repeat along a run.</param>
    public static Vector2I Piece(int corner, HullNeighbor side, HullNeighbor end, HullNeighbor past, int variant)
    {
        var column = (side, end) switch
        {
            (HullNeighbor.Joined, HullNeighbor.Joined) => (int)past,
            (HullNeighbor.Joined, _) => 2 + (int)end,
            (_, HullNeighbor.Joined) => 4 + (int)side,
            _ => 7 + 2 * ((int)side - 1) + ((int)end - 1),
        };
        return new Vector2I(column, corner * Variants + variant);
    }

    /// <summary>A quarter of a tile where the hull turns in one large curve from one outer face to another.</summary>
    /// <param name="corner">The quarter.</param>
    /// <param name="isSideOpen">Whether the sea is to the left or right of the quarter.</param>
    /// <param name="isEndOpen">Whether the sea is above or below it.</param>
    public static Vector2I Bend(int corner, bool isSideOpen, bool isEndOpen) =>
        new(BendColumn + (isSideOpen ? isEndOpen ? 0 : 2 : 1), corner * Variants);

    /// <summary>The cut corner of a room, over an open quarter.</summary>
    public static Vector2I RoomCorner(int corner) => new(corner, RoomCornerRow);

    /// <summary>A quarter of a lamp, on a level or an upright face.</summary>
    public static Vector2I Lamp(int corner, bool isUpright) => new(corner, LampRow + (isUpright ? 1 : 0));

    /// <summary>A quarter of the part of a clamp that stands out of a level or an upright outer face.</summary>
    public static Vector2I Clamp(int corner, bool isUpright) => new(corner, ClampRow + (isUpright ? 1 : 0));

    /// <summary>Whether a variant has a clamp around the hull.</summary>
    public static bool HasClamp(int variant) => variant % ClampSpacing == 0;

    /// <summary>The shadow in an open quarter from solids beside it, above or below it, and past its corner.</summary>
    public static Vector2I Shadow(int corner, bool side, bool end, bool past) =>
        new((side ? 1 : 0) + (end ? 2 : 0) + (past ? 4 : 0), corner);

    /// <summary>The hull shader reads what glows from the specular slot, because tiles cannot carry textures of their own.</summary>
    private static CanvasTexture LoadGlowing(string path)
    {
        var texture = LitTexture.Load(path);
        texture.SpecularTexture = GD.Load<Texture2D>($"{path}_glow.png");
        return texture;
    }

    private static void AddTiles(TileSetAtlasSource source, int columns, int rows)
    {
        for (var y = 0; y < rows; y++)
        {
            for (var x = 0; x < columns; x++)
            {
                source.CreateTile(new Vector2I(x, y));
            }
        }
    }

    private static Image DrawShadows()
    {
        const int Width = ShadowShapes * QuarterPixels;
        const int Height = Corners * QuarterPixels;
        var image = Image.CreateEmpty(Width, Height, false, Image.Format.Rgba8);
        for (var y = 0; y < Height; y++)
        {
            for (var x = 0; x < Width; x++)
            {
                var shape = x / QuarterPixels;
                var corner = y / QuarterPixels;
                var dx = (x % QuarterPixels + 0.5f) / QuarterPixels;
                var dy = (y % QuarterPixels + 0.5f) / QuarterPixels;
                dx = corner % 2 == 0 ? dx : 1 - dx;
                dy = corner < 2 ? dy : 1 - dy;
                var open = 1f;
                open *= (shape & 1) != 0 ? Openness(dx) : 1;
                open *= (shape & 2) != 0 ? Openness(dy) : 1;

                // With a solid on either side, the shadow of the corner itself is already part of theirs.
                open *= shape == 4 ? Openness(MathF.Min(1, MathF.Sqrt(dx * dx + dy * dy))) : 1;
                image.SetPixel(x, y, new Color(0, 0, 0, 1 - open));
            }
        }

        return image;
    }

    /// <summary>The share of light left at a distance from a solid, from 0 at its face to 1 out of its reach.</summary>
    private static float Openness(float distance) => 1 - ShadowStrength * MathF.Pow(1 - distance, 2);
}
