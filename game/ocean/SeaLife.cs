using System;
using Godot;

namespace Abyssal.Ocean;

/// <summary>
/// Groups of small animals that cross the distant ocean. They are scenery, far behind the world, and
/// nothing can reach them. All of them are drawn in one batch.
/// </summary>
public partial class SeaLife : MultiMeshInstance2D
{
    private Group[] _groups = [];
    private float _zoom = 1;
    private Vector2 _center;
    private Vector2 _view;

    /// <summary>Number of groups within one width of the area that repeats sideways.</summary>
    [Export] public int Groups { get; set; } = 4;

    /// <summary>Most animals in a group. Some have fewer.</summary>
    [Export] public int GroupSize { get; set; } = 16;

    /// <summary>Size, in world pixels, of the area that a group takes up.</summary>
    [Export] public Vector2 Spread { get; set; } = new(190, 70);

    /// <summary>Speed in world pixels per second.</summary>
    [Export] public float Speed { get; set; } = 26;

    /// <summary>Length of an animal in world pixels.</summary>
    [Export] public float AnimalSize { get; set; } = 15;

    /// <summary>How much they move with the camera: 0 stays in place on the screen, and 1 moves with the world.</summary>
    [Export] public float Parallax { get; set; } = 0.34f;

    /// <summary>Size of the area over which groups are spread. It repeats, so it is wider than any view.</summary>
    [Export] public Vector2 Range { get; set; } = new(3600, 520);

    /// <summary>Whether an animal is mirrored when it swims to the left.</summary>
    [Export] public bool FacesItsWay { get; set; } = true;

    [Export] public int Seed { get; set; } = 1;

    public override void _Ready()
    {
        var random = new Random(Seed);
        _groups = new Group[Groups];
        for (var i = 0; i < Groups; i++)
        {
            var offsets = new Vector3[random.Next(GroupSize / 2, GroupSize + 1)];
            for (var j = 0; j < offsets.Length; j++)
            {
                // Adding two random numbers gathers the group toward its middle.
                var x = random.NextSingle() + random.NextSingle() - 1;
                var y = random.NextSingle() + random.NextSingle() - 1;
                offsets[j] = new Vector3(x * Spread.X / 2, y * Spread.Y / 2, 0.7f + 0.5f * random.NextSingle());
            }

            var start = new Vector2(Range.X * (i + random.NextSingle()) / Groups, Range.Y * (random.NextSingle() - 0.5f));
            _groups[i] = new Group(start, random.Next(2) == 0 ? -1 : 1, random.NextSingle() * Mathf.Tau, offsets);
        }

        Multimesh = new MultiMesh
        {
            Mesh = new QuadMesh { Size = Vector2.One },
            TransformFormat = MultiMesh.TransformFormatEnum.Transform2D,
            InstanceCount = Groups * GroupSize,
        };
    }

    /// <summary>Places the animals for a view of the world.</summary>
    /// <param name="center">Middle of the view, in world pixels.</param>
    /// <param name="view">Size of the view, in world pixels.</param>
    /// <param name="horizon">Height in the world of the distant seabed.</param>
    /// <param name="zoom">Screen pixels per world pixel.</param>
    public void Follow(Vector2 center, Vector2 view, float horizon, float zoom)
    {
        _center = new Vector2(center.X, center.Y - horizon) * Parallax;
        _view = view;
        _zoom = zoom;
    }

    public override void _Process(double delta)
    {
        var time = Time.GetTicksMsec() / 1000f;
        var next = 0;
        foreach (var group in _groups)
        {
            var x = group.Start.X + group.Direction * Speed * time - _center.X;
            var middle = new Vector2(
                Mathf.PosMod(x, Range.X) - Range.X / 2,
                group.Start.Y - _center.Y - 130 + 14 * Mathf.Sin(time * 0.21f + group.Phase));
            foreach (var offset in group.Offsets)
            {
                // Each animal wanders a little around its own place in the group.
                var wander = new Vector2(
                    5 * Mathf.Sin(time * 0.7f + offset.X), 4 * Mathf.Sin(time * 0.9f + offset.Y));
                var size = AnimalSize * offset.Z * _zoom;
                var mirror = FacesItsWay ? group.Direction : 1;
                var position = (middle + new Vector2(offset.X, offset.Y) + wander + _view / 2) * _zoom;

                // A mesh has its top where the screen has its bottom.
                Multimesh.SetInstanceTransform2D(
                    next++, new Transform2D(new Vector2(size * mirror, 0), new Vector2(0, -size), position));
            }
        }

        Multimesh.VisibleInstanceCount = next;
    }

    private sealed record Group(Vector2 Start, int Direction, float Phase, Vector3[] Offsets);
}
