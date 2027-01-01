using Abyssal.Gameplay.Base;
using Abyssal.Simulation.World;
using Godot;

namespace Abyssal.World;

/// <summary>Converts between tiles, which are one meter wide, and Godot's pixels.</summary>
public static class WorldScale
{
    public const int PixelsPerTile = 32;

    public static TilePosition TileAt(Vector2 point) =>
        new(Mathf.FloorToInt(point.X / PixelsPerTile), Mathf.FloorToInt(point.Y / PixelsPerTile));

    public static Rect2 RectOf(TilePosition tile) =>
        new(tile.X * PixelsPerTile, tile.Y * PixelsPerTile, PixelsPerTile, PixelsPerTile);

    public static Rect2 RectOf(TileArea area) =>
        new(area.X * PixelsPerTile, area.Y * PixelsPerTile, area.Width * PixelsPerTile, area.Height * PixelsPerTile);

    public static Vector2 CenterOf(TilePosition tile) => RectOf(tile).GetCenter();
}
