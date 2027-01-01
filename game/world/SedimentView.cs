using System;
using System.Collections.Generic;
using Abyssal.Simulation.World;
using Godot;

namespace Abyssal.World;

/// <summary>
/// Lays loose sediment over the seabed as it was when the world began, so that its steps look like
/// slopes, and over the feet of what stands on it. It is a picture only: the ground under it stays made of
/// tiles. Where someone digs or builds, the sediment is gone for good, so worked ground keeps its edges.
/// </summary>
public partial class SedimentView : Node2D
{
    private const int ColumnsPerChunk = 16;
    private const int SamplesPerTile = 8;

    // Rows of the highest step that sediment smooths over completely.
    private const int MaxStep = 2;

    private readonly Dictionary<int, MeshInstance2D> _chunks = [];
    private readonly HashSet<int> _staleChunks = [];
    private TileWorld _world = null!;
    private int[] _ground = [];
    private bool[] _isDisturbed = [];
    private TileMaterial?[] _materials = [];

    /// <summary>How steep sediment lies, in tiles down for every tile sideways.</summary>
    [Export] public float Steepness { get; set; } = 0.5f;

    /// <summary>The thickest that sediment lies on the ground, in tiles.</summary>
    [Export] public float MaxDepth { get; set; } = 1.6f;

    /// <summary>How thick it lies on level ground, in tiles.</summary>
    [Export] public float LevelDepth { get; set; } = 0.16f;

    /// <summary>How far it covers the ground below it, in tiles, before it has faded out.</summary>
    [Export] public float Overlap { get; set; } = 0.45f;

    public void Setup(TileWorld world, TileWorldView view)
    {
        _world = world;
        _ground = new int[world.Width];
        _isDisturbed = new bool[world.Width];
        _materials = new TileMaterial?[world.Width];
        for (var x = 0; x < world.Width; x++)
        {
            _ground[x] = FindGround(x);
            _materials[x] = _ground[x] < world.Height ? world.SolidAt(new(x, _ground[x])) : null;
            _staleChunks.Add(x / ColumnsPerChunk);
        }

        view.TilesChanged += Follow;
    }

    /// <summary>The topmost row of ground in a column when the world began, below any structure.</summary>
    public int GroundRow(int column) => _ground[column];

    /// <summary>The row at which the seabed can be seen to begin at a point, in tiles from the top of the world.</summary>
    public float SurfaceAt(float x)
    {
        var column = Math.Clamp((int)x, 0, _world.Width - 1);
        return _ground[column] - DepthAt(column, x);
    }

    private void Follow(IReadOnlyList<TilePosition> changes)
    {
        foreach (var tile in changes)
        {
            // Only the ground's top tile and the open one above it can touch the sediment.
            if (!_isDisturbed[tile.X] && tile.Y <= _ground[tile.X] && tile.Y >= _ground[tile.X] - 1 && HasChanged(tile.X))
            {
                _isDisturbed[tile.X] = true;
                _staleChunks.Add((tile.X - 1) / ColumnsPerChunk);
                _staleChunks.Add(tile.X / ColumnsPerChunk);
                _staleChunks.Add(Math.Min(tile.X + 1, _world.Width - 1) / ColumnsPerChunk);
            }
        }

        foreach (var chunk in _staleChunks)
        {
            Rebuild(chunk);
        }

        _staleChunks.Clear();
    }

    private bool HasChanged(int x) =>
        _world.SolidAt(new(x, _ground[x])) is null || (_ground[x] > 0 && _world.SolidAt(new(x, _ground[x] - 1)) is not null);

    /// <summary>The topmost ground of a column, below any structure.</summary>
    private int FindGround(int x)
    {
        var y = 0;
        while (y < _world.Height && _world.SolidAt(new(x, y)) is null or { IsStructural: true })
        {
            y++;
        }

        return y;
    }

    private void Rebuild(int chunk)
    {
        if (_chunks.Remove(chunk, out var old))
        {
            old.QueueFree();
        }

        var first = chunk * ColumnsPerChunk;
        var last = Math.Min(first + ColumnsPerChunk, _world.Width);
        if (_materials[first] is not { } material)
        {
            return;
        }

        var points = new List<Vector2>();
        var uvs = new List<Vector2>();
        var indices = new List<int>();
        for (var i = first * SamplesPerTile; i < last * SamplesPerTile; i++)
        {
            // Every step has a side of its own on each of its two columns.
            var column = i / SamplesPerTile;
            AddSlice(column, (float)i / SamplesPerTile, (float)(i + 1) / SamplesPerTile);
        }

        if (points.Count == 0)
        {
            return;
        }

        var arrays = new Godot.Collections.Array();
        arrays.Resize((int)Mesh.ArrayType.Max);
        arrays[(int)Mesh.ArrayType.Vertex] = points.ToArray();
        arrays[(int)Mesh.ArrayType.TexUV] = uvs.ToArray();
        arrays[(int)Mesh.ArrayType.Index] = indices.ToArray();
        var mesh = new ArrayMesh();
        mesh.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, arrays);
        var instance = new MeshInstance2D { Mesh = mesh, Material = MaterialTileSet.SedimentOf(material) };
        AddChild(instance);
        _chunks[chunk] = instance;

        void AddSlice(int column, float left, float right)
        {
            var (leftDepth, rightDepth) = (DepthAt(column, left), DepthAt(column, right));
            if (leftDepth <= 0 && rightDepth <= 0)
            {
                return;
            }

            var start = points.Count;
            var overlap = OverlapOf(column);
            foreach (var (x, depth) in (ReadOnlySpan<(float, float)>)[(left, leftDepth), (right, rightDepth)])
            {
                var under = depth + overlap;
                points.Add(new Vector2(x, _ground[column] - depth) * WorldScale.PixelsPerTile);
                points.Add(new Vector2(x, _ground[column] + overlap) * WorldScale.PixelsPerTile);
                uvs.Add(Vector2.Zero);
                uvs.Add(new Vector2(under * WorldScale.PixelsPerTile, 1));
            }

            indices.AddRange([start, start + 1, start + 2, start + 2, start + 1, start + 3]);
        }
    }

    /// <summary>
    /// How far the sediment of a column covers its ground. Beside a step it goes on to the foot of that
    /// step, whose side would show through otherwise. Cliffs keep their faces.
    /// </summary>
    private float OverlapOf(int column)
    {
        var drop = 0;
        foreach (var other in (ReadOnlySpan<int>)[column - 1, column + 1])
        {
            if (other >= 0 && other < _world.Width && !IsBare(other) && _ground[other] - _ground[column] <= MaxStep)
            {
                drop = Math.Max(drop, _ground[other] - _ground[column]);
            }
        }

        return drop + Overlap;
    }

    /// <summary>How thick the sediment is at a point over a column. It thins out toward worked ground.</summary>
    private float DepthAt(int column, float x)
    {
        if (IsBare(column))
        {
            return 0;
        }

        float level = _ground[column];
        var surface = level;
        var reach = (int)MathF.Ceiling(MaxDepth / Steepness) + 1;
        for (var other = column - reach; other <= column + reach; other++)
        {
            if (other >= 0 && other < _world.Width && !IsBare(other))
            {
                var distance = MathF.Max(0, MathF.Max(other - x, x - other - 1));
                surface = MathF.Min(surface, _ground[other] + SlopeAfter(distance));
            }
        }

        var waves = 0.6f + 0.25f * MathF.Sin(x * 0.9f) + 0.15f * MathF.Sin(x * 2.3f + 1);
        var depth = MathF.Min(level - surface, MaxDepth) + LevelDepth * waves;
        var toLeft = IsBare(column - 1) ? x - column : 1;
        var toRight = IsBare(column + 1) ? column + 1 - x : 1;
        return depth * Mathf.SmoothStep(0, 1, MathF.Min(toLeft, toRight));
    }

    /// <summary>How far a slope has gone down at a distance from its crest, which is rounded.</summary>
    private float SlopeAfter(float distance)
    {
        const float Rounding = 0.9f;
        return distance < Rounding
            ? Steepness * distance * distance / (2 * Rounding)
            : Steepness * (distance - Rounding / 2);
    }

    private bool IsBare(int column) =>
        column >= 0 && column < _world.Width && (_isDisturbed[column] || _materials[column] is null);
}
