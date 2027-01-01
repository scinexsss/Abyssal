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
/// Builds the tile sets that <see cref="HullView"/> draws with, from the sheets that art/blender/structure.py
/// and art/blender/walls.py render. The layout here must match theirs.
/// </summary>
public static class HullTileSet
{
    /// <summary>Source of the pieces in the set that <see cref="CreatePieces"/> returns.</summary>
    public const int Pieces = 0;

    /// <summary>Source of the shadows in the set that <see cref="CreatePieces"/> returns.</summary>
    public const int Shadows = 1;

    /// <summary>Scale of layers that use these sets. The art has more pixels than the world has units.</summary>
    public const float LayerScale = (float)WorldScale.PixelsPerTile / TilePixels;

    /// <summary>Number of looks that repeat along a straight wall or floor.</summary>
    public const int Variants = 4;

    /// <summary>The variant with nothing particular on it, for tiles that are not in a straight run.</summary>
    public const int PlainVariant = 1;

    /// <summary>Number of back wall panels that differ before they repeat.</summary>
    public const int WallColumns = 4;

    private const int TilePixels = 128;
    private const int QuarterPixels = TilePixels / 2;
    private const int Margin = 16;

    private const int BracketColumn = 11;
    private const int FlatLampColumn = 12;
    private const int UprightLampColumn = 13;
    private const int PieceColumns = 14;
    private const int WallRows = 3;

    private const int Corners = 4;
    private const int ShadowShapes = 8;
    private const float ShadowStrength = 0.62f;

    /// <summary>Quarters of tiles: structure, its trim and the shadow it casts.</summary>
    public static TileSet CreatePieces()
    {
        var texture = LitTexture.Load("res://world/hull/pieces");

        // The hull shader reads what glows from here, because tiles cannot carry textures of their own.
        texture.SpecularTexture = GD.Load<Texture2D>("res://world/hull/pieces_glow.png");
        var tileSet = new TileSet { TileSize = Vector2I.One * QuarterPixels };
        var pieces = new TileSetAtlasSource
        {
            Texture = texture,
            Margins = Vector2I.One * Margin,
            Separation = Vector2I.One * (2 * Margin),
            TextureRegionSize = tileSet.TileSize,
            UseTexturePadding = false,
        };
        AddTiles(pieces, PieceColumns, Corners * Variants);
        tileSet.AddSource(pieces, Pieces);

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

    /// <summary>A brace that fills the corner of an open quarter.</summary>
    public static Vector2I Bracket(int corner) => new(BracketColumn, corner * Variants);

    /// <summary>A quarter of a lamp, set into a level or an upright face.</summary>
    public static Vector2I Lamp(int corner, bool isUpright) =>
        new(isUpright ? UprightLampColumn : FlatLampColumn, corner * Variants);

    /// <summary>The shadow in an open quarter from solids beside it, above or below it, and past its corner.</summary>
    public static Vector2I Shadow(int corner, bool side, bool end, bool past) =>
        new((side ? 1 : 0) + (end ? 2 : 0) + (past ? 4 : 0), corner);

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
