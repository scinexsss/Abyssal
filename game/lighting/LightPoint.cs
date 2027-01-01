using Godot;

namespace Abyssal.Lighting;

/// <summary>
/// A light that belongs to a machine or a character. <see cref="WorldLighting"/> spreads it through the
/// tiles around it while it is visible. Lamps that are tiles get their light from their material instead.
/// </summary>
public partial class LightPoint : Node2D
{
    public static readonly StringName Group = "light_points";

    [Export] public Color Color { get; set; } = Colors.White;

    /// <summary>Brightness, where 1 shows artwork at this point as it was drawn.</summary>
    [Export] public float Brightness { get; set; } = 0.6f;

    /// <summary>Length of a beam, in tiles, toward the node's right. Without one, it shines all around.</summary>
    [Export] public float BeamLength { get; set; }

    /// <summary>Angle between the edges of the beam, in degrees.</summary>
    [Export] public float BeamWidth { get; set; } = 40;

    public override void _EnterTree() => AddToGroup(Group);
}
