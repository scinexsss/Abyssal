using Godot;

namespace Abyssal.Characters;

/// <summary>
/// A picture that bends with a chain of joints, such as a whole arm from the shoulder to the fingers.
/// The picture shows the limb in one piece and straight, and only the surroundings of a joint bend,
/// so cloth runs on over elbows and knees without a seam.
/// </summary>
/// <remarks>
/// The picture's rows turn about each joint, from not at all to as far as the joint is turned. Limbs must
/// therefore hang straight down in it. Where the joints are in the scene is where they are in the picture.
/// </remarks>
public partial class BentSprite : Node2D
{
    private const int RowsPerBend = 16;

    private Vector2[] _rest = [];
    private float[] _turns = [];
    private Vector2[] _moves = [];
    private float[] _rows = [];
    private int[] _triangles = [];
    private Vector2[] _points = [];
    private Vector2[] _places = [];
    private Color[] _colors = [];
    private Texture2D? _picture;

    /// <summary>The joints that move the picture, from the hips outward. Each is a child of the one before.</summary>
    [Export] public Node2D[] Joints { get; set; } = [];

    /// <summary>
    /// For each joint, the height in pixels over which the picture bends there. Above zero it moves what is
    /// below the joint, under zero what is above it, and at zero the whole picture.
    /// </summary>
    [Export] public float[] Bends { get; set; } = [];

    /// <summary>What the picture covers, in pixels around this node.</summary>
    [Export] public Rect2 Area { get; set; }

    public Texture2D? Picture
    {
        get => _picture;
        set
        {
            _picture = value;
            QueueRedraw();
        }
    }

    public override void _Ready()
    {
        _rest = new Vector2[Joints.Length];
        _turns = new float[Joints.Length];
        _moves = new Vector2[Joints.Length];
        var place = Vector2.Zero;
        for (var i = 0; i < Joints.Length; i++)
        {
            place += Joints[i].Position;
            _rest[i] = place;
        }

        LayOutRows();
    }

    public override void _Process(double delta) => QueueRedraw();

    public override void _Draw()
    {
        if (Picture is null)
        {
            return;
        }

        for (var i = 0; i < Joints.Length; i++)
        {
            _turns[i] = Joints[i].Rotation;
            _moves[i] = Joints[i].Position - (i == 0 ? _rest[0] : _rest[i] - _rest[i - 1]);
        }

        for (var row = 0; row < _rows.Length; row++)
        {
            var bent = TransformOf(_rows[row]);
            _points[2 * row] = bent * new Vector2(Area.Position.X, _rows[row]);
            _points[2 * row + 1] = bent * new Vector2(Area.End.X, _rows[row]);
        }

        RenderingServer.CanvasItemAddTriangleArray(
            GetCanvasItem(), _triangles, _points, _colors, _places, texture: Picture.GetRid());
    }

    private Transform2D TransformOf(float height)
    {
        var total = Transform2D.Identity;
        for (var i = 0; i < Joints.Length; i++)
        {
            var share = ShareOf(i, height);
            var turned = new Transform2D(_turns[i] * share, _rest[i] + _moves[i] * share);
            total *= turned.TranslatedLocal(-_rest[i]);
        }

        return total;
    }

    /// <summary>How much of a joint's movement a row takes part in.</summary>
    private float ShareOf(int joint, float height)
    {
        var bend = Bends[joint];
        return bend == 0 ? 1 : Mathf.SmoothStep(0, 1, 0.5f + (height - _rest[joint].Y) / bend);
    }

    private void LayOutRows()
    {
        var rows = new System.Collections.Generic.SortedSet<float> { Area.Position.Y, Area.End.Y };
        for (var i = 0; i < Joints.Length; i++)
        {
            for (var step = 0; step < RowsPerBend && Bends[i] != 0; step++)
            {
                var height = _rest[i].Y + (step / (RowsPerBend - 1f) - 0.5f) * Mathf.Abs(Bends[i]);
                rows.Add(Mathf.Clamp(height, Area.Position.Y, Area.End.Y));
            }
        }

        _rows = [.. rows];
        _points = new Vector2[2 * _rows.Length];
        _places = new Vector2[2 * _rows.Length];
        _colors = new Color[2 * _rows.Length];
        _triangles = new int[6 * (_rows.Length - 1)];
        System.Array.Fill(_colors, Colors.White);
        for (var row = 0; row < _rows.Length; row++)
        {
            var down = (_rows[row] - Area.Position.Y) / Area.Size.Y;
            _places[2 * row] = new Vector2(0, down);
            _places[2 * row + 1] = new Vector2(1, down);
            if (row > 0)
            {
                var corner = 2 * row;
                int[] pair = [corner - 2, corner - 1, corner, corner - 1, corner + 1, corner];
                pair.CopyTo(_triangles, 6 * (row - 1));
            }
        }
    }
}
