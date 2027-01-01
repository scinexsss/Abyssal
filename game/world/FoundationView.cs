using System.Collections.Generic;
using Abyssal.Gameplay.Base;
using Abyssal.Lighting;
using Abyssal.Simulation.World;
using Godot;

namespace Abyssal.World;

/// <summary>
/// Draws the supports that <see cref="Foundations"/> works out. It is behind the ground, which hides what
/// is buried until someone digs there. The regions match the sheet that art/drawing/supports.py draws.
/// </summary>
public partial class FoundationView : Node2D
{
    private const float PixelsPerTile = 128;
    private const float Scaling = WorldScale.PixelsPerTile / PixelsPerTile;

    private static readonly Rect2 Bracket = new(0, 0, 320, 120);
    private static readonly Rect2 Collar = new(320, 0, 220, 120);
    private static readonly Rect2 Column = new(544, 0, 140, 160);
    private static readonly Rect2 Pile = new(688, 0, 120, 160);
    private static readonly Rect2 Joint = new(816, 0, 96, 96);
    private static readonly Rect2 Footing = new(0, 176, 560, 240);
    private static readonly Rect2 Skirt = new(576, 176, 560, 160);
    private static readonly Rect2 Beam = new(0, 432, 1800, 64);

    private static readonly Color UngroundedColor = new(1, 0.35f, 0.3f);

    // Rows of the footing that stand above the ground, and of the collar above the footing.
    private const float FootingHeight = 1.4f;
    private const float CollarHeight = 0.8f;
    private const float BracketHeight = 0.7f;

    private Foundations _foundations = null!;
    private CanvasTexture _parts = null!;

    /// <summary>Marks supports that reach no ground in red, to find them while building or testing.</summary>
    [Export] public bool MarkUngrounded { get; set; }

    public void Setup(Foundations foundations, TileWorldView view)
    {
        _foundations = foundations;
        _parts = LitTexture.Load("res://world/hull/supports");
        view.TilesChanged += Follow;
    }

    public override void _Draw()
    {
        foreach (var (left, right) in _foundations.Braces)
        {
            DrawBrace(left, right);
        }

        foreach (var support in _foundations.Supports)
        {
            DrawSupport(support);
        }
    }

    private void Follow(IReadOnlyList<TilePosition> changes)
    {
        _foundations.Update(changes);
        QueueRedraw();
    }

    private void DrawSupport(Support support)
    {
        var x = support.Top.X + 0.5f;
        float top = support.Top.Y + 1;
        if (support.GroundRow is not { } ground)
        {
            // Nothing stands on water. Only the bracket stays, as a place where a support is missing.
            DrawPart(Bracket, x, top, MarkUngrounded ? UngroundedColor : Colors.White);
            return;
        }

        var footing = Mathf.Max(ground - FootingHeight, top + BracketHeight);
        var footingEnd = footing + Footing.Size.Y / PixelsPerTile;
        DrawRun(Pile, x, footing + 1, support.PileRow + 1);
        DrawRun(Column, x, top, footing);
        DrawRun(Skirt, x, footingEnd - 0.1f, support.FootingRow + 1);
        DrawPart(Footing, x, footing, Colors.White);
        DrawPart(Collar, x, Mathf.Max(footing - CollarHeight, top + 0.3f), Colors.White);
        DrawPart(Bracket, x, top, Colors.White);
    }

    private void DrawBrace(Support left, Support right)
    {
        var top = left.Top.Y + 1 + 0.45f;
        Vector2 leftTop = new(left.Top.X + 1.1f, top), rightTop = new(right.Top.X - 0.1f, top);
        Vector2 leftFoot = new(left.Top.X + 1.3f, left.GroundRow!.Value - FootingHeight - 0.15f);
        Vector2 rightFoot = new(right.Top.X - 0.3f, right.GroundRow!.Value - FootingHeight - 0.15f);
        DrawBeam(leftTop, rightFoot);
        DrawBeam(leftFoot, rightTop);
        var crossing = (Vector2)Geometry2D.SegmentIntersectsSegment(leftTop, rightFoot, leftFoot, rightTop);
        DrawPart(Joint, crossing.X, crossing.Y - Joint.Size.Y / PixelsPerTile / 2, Colors.White);
    }

    private void DrawBeam(Vector2 from, Vector2 to)
    {
        var length = from.DistanceTo(to) * PixelsPerTile;
        DrawSetTransform(from * WorldScale.PixelsPerTile, from.AngleToPoint(to), Vector2.One * Scaling);
        DrawTextureRectRegion(
            _parts,
            new Rect2(0, -Beam.Size.Y / 2, length, Beam.Size.Y),
            new Rect2(Beam.Position, Mathf.Min(length, Beam.Size.X), Beam.Size.Y));
        DrawSetTransform(Vector2.Zero);
    }

    /// <summary>Draws a part below a point, in tiles, with the point in the middle of its upper side.</summary>
    private void DrawPart(Rect2 part, float x, float y, Color color)
    {
        var size = part.Size * Scaling;
        var corner = new Vector2(x * WorldScale.PixelsPerTile - size.X / 2, y * WorldScale.PixelsPerTile);
        DrawTextureRectRegion(_parts, new Rect2(corner, size), part, color);
    }

    /// <summary>Repeats a part downward from one row to another, and cuts the last one off.</summary>
    private void DrawRun(Rect2 part, float x, float from, float to)
    {
        var rows = part.Size.Y / PixelsPerTile;
        for (var y = from; y < to; y += rows)
        {
            var share = Mathf.Min(1, (to - y) / rows);
            DrawPart(part with { Size = new Vector2(part.Size.X, part.Size.Y * share) }, x, y, Colors.White);
        }
    }
}
