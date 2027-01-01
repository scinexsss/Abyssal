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

    /// <summary>The tiles that a canvas item's camera can see, and a margin of tiles around them.</summary>
    public static Rect2I TilesInView(CanvasItem item, int margin)
    {
        var view = item.GetViewport().GetCanvasTransform().AffineInverse() * item.GetViewportRect();
        var first = TileAt(view.Position);

        // The size depends only on the zoom, so that moving does not change it.
        var size = (Vector2I)(view.Size / PixelsPerTile).Ceil() + Vector2I.One * (2 * margin + 1);
        return new Rect2I(first.X - margin, first.Y - margin, size);
    }

    public static Vector2 CenterOf(TilePosition tile) => RectOf(tile).GetCenter();
}
