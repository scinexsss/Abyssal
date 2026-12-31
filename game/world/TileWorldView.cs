using System;
using System.Collections.Generic;
using Abyssal.Simulation.World;
using Godot;

namespace Abyssal.World;

/// <summary>
/// Draws a <see cref="TileWorld"/> with one tile map layer per phase, in front of a <see cref="BackWall"/>,
/// updating only changed tiles.
/// </summary>
public partial class TileWorldView : Node2D
{
    private static readonly (int X, int Y, MaterialTileSet.Outline Side)[] Neighbors =
    [
        (0, -1, MaterialTileSet.Outline.Top),
        (1, -1, MaterialTileSet.Outline.TopRight),
        (1, 0, MaterialTileSet.Outline.Right),
        (1, 1, MaterialTileSet.Outline.BottomRight),
        (0, 1, MaterialTileSet.Outline.Bottom),
        (-1, 1, MaterialTileSet.Outline.BottomLeft),
        (-1, 0, MaterialTileSet.Outline.Left),
        (-1, -1, MaterialTileSet.Outline.TopLeft),
    ];

    private readonly List<TilePosition> _changes = [];
    private readonly HashSet<TilePosition> _solidsToRedraw = [];

    private TileMapLayer _backWall = null!;
    private TileMapLayer _gas = null!;
    private TileMapLayer _liquid = null!;
    private TileMapLayer _solid = null!;
    private TileWorld? _world;
    private Func<TilePosition, TileMaterial?> _solidAt = null!;

    public override void _Ready()
    {
        _backWall = GetNode<TileMapLayer>("BackWall");
        _gas = GetNode<TileMapLayer>("Gas");
        _liquid = GetNode<TileMapLayer>("Liquid");
        _solid = GetNode<TileMapLayer>("Solid");
    }

    /// <summary>
    /// Starts showing a new world. All of its tiles count as changed after it is generated, so the
    /// first update draws the whole map.
    /// </summary>
    public void Show(TileWorld world, BackWall backWall)
    {
        var tileSet = MaterialTileSet.Create(world.Materials);
        foreach (var layer in new[] { _backWall, _gas, _liquid, _solid })
        {
            layer.Clear();
            layer.TileSet = tileSet;
        }

        _world = world;
        _solidAt = position => SolidAt(world, position);
        DrawBackWall(world, backWall);
        DrawChanges(world);
    }

    public override void _Process(double delta)
    {
        if (_world is not null)
        {
            DrawChanges(_world);
        }
    }

    private void DrawChanges(TileWorld world)
    {
        _changes.Clear();
        world.TakeChanges(_changes);
        if (_changes.Count == 0)
        {
            return;
        }

        _solidsToRedraw.Clear();
        foreach (var position in _changes)
        {
            DrawFluids(world, position);

            // The outline of a solid depends on its neighbors, so those are redrawn too.
            _solidsToRedraw.Add(position);
            foreach (var (x, y, _) in Neighbors)
            {
                _solidsToRedraw.Add(new(position.X + x, position.Y + y));
            }
        }

        foreach (var position in _solidsToRedraw)
        {
            if (world.Contains(position))
            {
                DrawSolid(world, position);
            }
        }
    }

    private void DrawFluids(TileWorld world, TilePosition position)
    {
        var tile = world[position];
        SetCell(_gas, position, tile.Main(MaterialPhase.Gas, world.Materials), MaterialTileSet.GasTile);

        var liquid = tile.Main(MaterialPhase.Liquid, world.Materials);
        var fraction = tile.FractionOf(MaterialPhase.Liquid, world.Materials);
        SetCell(_liquid, position, liquid, MaterialTileSet.LiquidTile(fraction));
    }

    private void DrawSolid(TileWorld world, TilePosition position)
    {
        var solid = SolidAt(world, position);
        SetCell(_solid, position, solid, SolidTile(world, position, solid, _solidAt));
    }

    private void DrawBackWall(TileWorld world, BackWall backWall)
    {
        Func<TilePosition, TileMaterial?> wallAt = position => backWall[position];
        for (var y = 0; y < world.Height; y++)
        {
            for (var x = 0; x < world.Width; x++)
            {
                // Outlined like the solids that started in front of it, so that it never shows around them.
                var position = new TilePosition(x, y);
                var material = backWall[position];
                SetCell(_backWall, position, material, SolidTile(world, position, material, wallAt));
            }
        }
    }

    /// <summary>Picks the solid tile whose outline suits the materials around it.</summary>
    private static Vector2I SolidTile(
        TileWorld world,
        TilePosition position,
        TileMaterial? solid,
        Func<TilePosition, TileMaterial?> materialAt)
    {
        var outline = MaterialTileSet.Outline.None;
        var isOpen = false;
        if (solid is not null)
        {
            foreach (var (x, y, side) in Neighbors)
            {
                var neighbor = new TilePosition(position.X + x, position.Y + y);
                if (!world.Contains(neighbor))
                {
                    continue;
                }

                var other = materialAt(neighbor);
                isOpen |= other is null;
                if (IsOutlined(solid, other))
                {
                    outline |= side;
                }
            }
        }

        return MaterialTileSet.SolidTile(outline, isOpen);
    }

    /// <summary>
    /// A solid is outlined against open space, and against materials listed before it in the data
    /// file. That way only one of two touching materials draws the line between them.
    /// </summary>
    private static bool IsOutlined(TileMaterial solid, TileMaterial? neighbor) =>
        neighbor is null || neighbor.Index < solid.Index;

    private static TileMaterial? SolidAt(TileWorld world, TilePosition position) =>
        world[position].Main(MaterialPhase.Solid, world.Materials);

    private static void SetCell(TileMapLayer layer, TilePosition position, TileMaterial? material, Vector2I tile)
    {
        var cell = new Vector2I(position.X, position.Y);
        if (material is null)
        {
            layer.EraseCell(cell);
        }
        else
        {
            layer.SetCell(cell, material.Index, tile);
        }
    }
}
