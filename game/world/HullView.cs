using System;
using System.Collections.Generic;
using Abyssal.Gameplay.Base;
using Abyssal.Simulation.World;
using Godot;

namespace Abyssal.World;

/// <summary>
/// Draws hulls, floors, walls and the panels behind rooms from pieces that suit what is around them.
/// Structure is drawn a quarter of a tile at a time, which needs far fewer pieces than whole tiles.
/// Collisions stay with the solid layer of <see cref="TileWorldView"/>.
/// </summary>
public partial class HullView : Node2D
{
    private const int CornersPerTile = 4;

    private TileMapLayer _walls = null!;
    private TileMapLayer _shadows = null!;
    private TileMapLayer _pieces = null!;
    private TileMapLayer _trim = null!;
    private TileWorld _world = null!;
    private BackWall _backWall = null!;
    private IReadOnlyList<TileArea> _hatches = [];

    public override void _Ready()
    {
        _walls = GetNode<TileMapLayer>("Walls");
        _shadows = GetNode<TileMapLayer>("Shadows");
        _pieces = GetNode<TileMapLayer>("Pieces");
        _trim = GetNode<TileMapLayer>("Trim");
    }

    /// <summary>Starts showing a world. Tiles appear as they are redrawn.</summary>
    /// <param name="world">The world to show.</param>
    /// <param name="backWall">What is behind it.</param>
    /// <param name="hatches">Openings that the structure above continues into.</param>
    public void Setup(TileWorld world, BackWall backWall, IReadOnlyList<TileArea> hatches)
    {
        _hatches = hatches;
        _world = world;
        _backWall = backWall;
        var pieces = HullTileSet.CreatePieces();
        foreach (var layer in new[] { _walls, _shadows, _pieces, _trim })
        {
            layer.Clear();
            layer.TileSet = layer == _walls ? HullTileSet.CreateWalls() : pieces;
            layer.Scale = Vector2.One * HullTileSet.LayerScale;
        }
    }

    /// <summary>Colors the glow of every lamp in the structure. White shows it as it was drawn.</summary>
    public void TintLamps(Color tint) => ((ShaderMaterial)_trim.Material).SetShaderParameter("glow_tint", tint);

    /// <summary>Draws a tile again after it or one of the eight around it changed.</summary>
    public void Redraw(TilePosition position)
    {
        var solid = _world.SolidAt(position);
        DrawWall(position, solid);
        for (var corner = 0; corner < CornersPerTile; corner++)
        {
            var cell = new Vector2I(position.X * 2 + corner % 2, position.Y * 2 + corner / 2);
            _pieces.EraseCell(cell);
            _shadows.EraseCell(cell);
            _trim.EraseCell(cell);
            if (solid is { IsStructural: true })
            {
                DrawPiece(position, corner, cell);
            }
            else if (solid is null && _backWall[position] is not null)
            {
                DrawShadow(position, corner, cell);
            }
        }

        if (solid is { IsStructural: true, Light: not null })
        {
            DrawLamp(position);
        }
    }

    private static (int X, int Y) DirectionOf(int corner) => (corner % 2 * 2 - 1, corner / 2 * 2 - 1);

    private void DrawWall(TilePosition position, TileMaterial? solid)
    {
        var cell = new Vector2I(position.X, position.Y);
        if (solid is not null || _backWall[position] is not { IsStructural: true } || _backWall.IsWindow(position))
        {
            _walls.EraseCell(cell);
            return;
        }

        var row = SolidBeside(position, 0, 1) is not null ? 2
            : SolidBeside(position, 0, -1) is not null ? 0
            : 1;
        _walls.SetCell(cell, 0, new Vector2I(position.X % HullTileSet.WallColumns, row));
    }

    private void DrawPiece(TilePosition position, int corner, Vector2I cell)
    {
        var (x, y) = DirectionOf(corner);
        var side = NeighborAt(position, x, 0);
        var end = NeighborAt(position, 0, y);
        var variant = VariantAt(position);
        var tile = IsBend(position) && (side == HullNeighbor.Sea || end == HullNeighbor.Sea)
            ? HullTileSet.Bend(corner, side == HullNeighbor.Sea, end == HullNeighbor.Sea)
            : HullTileSet.Piece(corner, side, end, NeighborAt(position, x, y), variant);
        _pieces.SetCell(cell, HullTileSet.Pieces, tile);
        if (HullTileSet.HasClamp(variant) && (side == HullNeighbor.Sea || end == HullNeighbor.Sea))
        {
            _trim.SetCell(cell, HullTileSet.Trim, HullTileSet.Clamp(corner, isUpright: side == HullNeighbor.Sea));
        }
    }

    private void DrawShadow(TilePosition position, int corner, Vector2I cell)
    {
        var (x, y) = DirectionOf(corner);
        var side = SolidBeside(position, x, 0);
        var end = SolidBeside(position, 0, y);
        var past = SolidBeside(position, x, y);
        if (side is not null || end is not null || past is not null)
        {
            var tile = HullTileSet.Shadow(corner, side is not null, end is not null, past is not null);
            _shadows.SetCell(cell, HullTileSet.Shadows, tile);
        }

        if (side is { IsStructural: true } && end is { IsStructural: true })
        {
            _trim.SetCell(cell, HullTileSet.Trim, HullTileSet.RoomCorner(corner));
        }
    }

    /// <summary>Sets a lamp into the side it lights best: downward, then up, then sideways.</summary>
    private void DrawLamp(TilePosition position)
    {
        ReadOnlySpan<(int X, int Y)> sides = [(0, 1), (0, -1), (-1, 0), (1, 0)];
        foreach (var (x, y) in sides)
        {
            if (NeighborAt(position, x, y) == HullNeighbor.Joined)
            {
                continue;
            }

            for (var corner = 0; corner < CornersPerTile; corner++)
            {
                var (cornerX, cornerY) = DirectionOf(corner);
                if (cornerX == x || cornerY == y)
                {
                    var cell = new Vector2I(position.X * 2 + corner % 2, position.Y * 2 + corner / 2);
                    _trim.SetCell(cell, HullTileSet.Trim, HullTileSet.Lamp(corner, isUpright: x != 0));
                }
            }

            return;
        }
    }

    /// <summary>Whether the hull turns here, with the sea on two sides that meet and structure on the others.</summary>
    private bool IsBend(TilePosition position)
    {
        var left = NeighborAt(position, -1, 0);
        var right = NeighborAt(position, 1, 0);
        var up = NeighborAt(position, 0, -1);
        var down = NeighborAt(position, 0, 1);
        return AreSeaAndJoined(left, right) && AreSeaAndJoined(up, down);

        static bool AreSeaAndJoined(HullNeighbor one, HullNeighbor other) =>
            (one, other) is (HullNeighbor.Sea, HullNeighbor.Joined) or (HullNeighbor.Joined, HullNeighbor.Sea);
    }

    /// <summary>
    /// Clamps and plates repeat along straight runs only, where they line up with each other. They keep
    /// away from structure that turns off, which has corners of its own.
    /// </summary>
    private int VariantAt(TilePosition position)
    {
        var isLevel = IsJoined(position, -1, 0) && IsJoined(position, 1, 0);
        var isUpright = IsJoined(position, 0, -1) && IsJoined(position, 0, 1);
        if (IsJoined(position, -1, -1) || IsJoined(position, 1, -1) || IsJoined(position, -1, 1) || IsJoined(position, 1, 1))
        {
            return HullTileSet.PlainVariant;
        }

        return (isLevel, isUpright) switch
        {
            (true, false) => position.X % HullTileSet.Variants,
            (false, true) => position.Y % HullTileSet.Variants,
            _ => HullTileSet.PlainVariant,
        };
    }

    private bool IsJoined(TilePosition position, int x, int y) => NeighborAt(position, x, y) == HullNeighbor.Joined;

    private HullNeighbor NeighborAt(TilePosition position, int x, int y)
    {
        var neighbor = new TilePosition(position.X + x, position.Y + y);
        if (!_world.Contains(neighbor))
        {
            return HullNeighbor.Joined;
        }

        return _world.SolidAt(neighbor) switch
        {
            { IsStructural: true } => HullNeighbor.Joined,
            null when IsHatch(neighbor) => y > 0 ? HullNeighbor.Joined : HullNeighbor.Room,
            null when _backWall[neighbor] is { IsStructural: true } => HullNeighbor.Room,
            _ => HullNeighbor.Sea,
        };
    }

    private bool IsHatch(TilePosition position)
    {
        foreach (var hatch in _hatches)
        {
            if (hatch.Contains(position))
            {
                return true;
            }
        }

        return false;
    }

    private TileMaterial? SolidBeside(TilePosition position, int x, int y)
    {
        var neighbor = new TilePosition(position.X + x, position.Y + y);
        return _world.Contains(neighbor) ? _world.SolidAt(neighbor) : null;
    }
}
