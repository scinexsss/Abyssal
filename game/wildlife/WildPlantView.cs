using Abyssal.Gameplay.Wildlife;
using Godot;

namespace Abyssal.Wildlife;

/// <summary>The picture of one wild plant, which rises as the plant grows. Its origin is the plant's foot.</summary>
public partial class WildPlantView : Node2D
{
    private WildPlant _plant = null!;
    private Vector2 _grownScale;

    /// <summary>Share of the full height that is left when it is cut.</summary>
    [Export] public float CutHeight { get; set; } = 0.2f;

    /// <param name="plant">The plant to follow.</param>
    /// <param name="size">Its size when grown, compared to the scene. A negative width mirrors it.</param>
    public void Show(WildPlant plant, Vector2 size)
    {
        _plant = plant;
        _grownScale = size;
    }

    public override void _Process(double delta) =>
        Scale = _grownScale * new Vector2(1, Mathf.Lerp(CutHeight, 1, (float)_plant.Plant.Growth));
}
