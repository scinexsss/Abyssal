using System.Collections.Generic;
using Abyssal.Simulation.World;
using Godot;

namespace Abyssal.World;

/// <summary>Draws a <see cref="TileWorld"/> with one tile map layer per phase, updating only changed tiles.</summary>
public partial class TileWorldView : Node2D
{
    private readonly List<TilePosition> _changes = [];
    private readonly HashSet<TilePosition> _solidsToRedraw = [];

    private TileMapLayer _gas = null!;
    private TileMapLayer _liquid = null!;
    private TileMapLayer _solid = null!;
    private TileWorld? _world;

    public override void _Ready()
    {
        _gas = GetNode<TileMapLayer>("Gas");
        _liquid = GetNode<TileMapLayer>("Liquid");
        _solid = GetNode<TileMapLayer>("Solid");
    }

    /// <summary>
    /// Starts showing a new world. All of its tiles count as changed after it is generated, so the
    /// first update draws the whole map.
    /// </summary>
    public void Show(TileWorld world)
    {
        var tileSet = MaterialTileSet.Create(world.Materials);
        foreach (var layer in new[] { _gas, _liquid, _solid })
        {
            layer.Clear();
            layer.TileSet = tileSet;
        }

        _world = world;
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

            // The edges of a solid depend on its neighbors, so those are redrawn too.
            _solidsToRedraw.Add(position);
            _solidsToRedraw.Add(position with { X = position.X - 1 });
            _solidsToRedraw.Add(position with { X = position.X + 1 });
            _solidsToRedraw.Add(position with { Y = position.Y - 1 });
            _solidsToRedraw.Add(position with { Y = position.Y + 1 });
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
        var edges = MaterialTileSet.Edges.None;
        if (solid is not null)
        {
            AddEdge(position with { Y = position.Y - 1 }, MaterialTileSet.Edges.Top);
            AddEdge(position with { X = position.X + 1 }, MaterialTileSet.Edges.Right);
            AddEdge(position with { Y = position.Y + 1 }, MaterialTileSet.Edges.Bottom);
            AddEdge(position with { X = position.X - 1 }, MaterialTileSet.Edges.Left);
        }

        var variant = (int)(GD.Hash(new Vector2I(position.X, position.Y)) & (MaterialTileSet.SolidVariants - 1));
        SetCell(_solid, position, solid, MaterialTileSet.SolidTile(edges, variant));

        void AddEdge(TilePosition neighbor, MaterialTileSet.Edges edge)
        {
            if (world.Contains(neighbor) && SolidAt(world, neighbor) is null)
            {
                edges |= edge;
            }
        }
    }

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
