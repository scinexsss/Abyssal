using Abyssal.Gameplay.Base;
using Godot;

namespace Abyssal.Base;

/// <summary>The picture of a plant pot, whose plants rise out of it as they grow.</summary>
public partial class PlantPotArt : FixtureArt
{
    private Vector2 _grownScale;

    /// <summary>The plants, standing on their own origin.</summary>
    [Export] public Node2D Plants { get; set; } = null!;

    /// <summary>Share of the full height that is left when they are cut.</summary>
    [Export] public float CutHeight { get; set; } = 0.25f;

    public override void _Ready() => _grownScale = Plants.Scale;

    public override void Show(Fixture fixture, double delta)
    {
        if (fixture.PlantPot is { } pot)
        {
            Plants.Scale = _grownScale * new Vector2(1, Mathf.Lerp(CutHeight, 1, (float)pot.Growth));
        }
    }
}
