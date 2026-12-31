using Abyssal.Gameplay.Base;
using Abyssal.World;
using Godot;

namespace Abyssal.Base;

/// <summary>Draws the fixtures and hatches of a <see cref="ResearchBase"/>.</summary>
public partial class BaseView : Node2D
{
    private WaterLock _waterLock = null!;
    private HatchView _innerHatch = null!;
    private HatchView _outerHatch = null!;

    [Export] public PackedScene HatchScene { get; set; } = null!;

    public void Show(ResearchBase researchBase)
    {
        foreach (var fixture in researchBase.Fixtures)
        {
            AddChild(new FixtureView(fixture));
        }

        _waterLock = researchBase.WaterLock;
        _innerHatch = AddHatch(_waterLock.InnerHatch);
        _outerHatch = AddHatch(_waterLock.OuterHatch);
    }

    public override void _PhysicsProcess(double delta)
    {
        _innerHatch.IsOpen = _waterLock.IsInnerHatchOpen;
        _outerHatch.IsOpen = _waterLock.IsOuterHatchOpen;
    }

    private HatchView AddHatch(TileArea area)
    {
        var hatch = HatchScene.Instantiate<HatchView>();
        hatch.Position = WorldScale.RectOf(area).Position;
        AddChild(hatch);
        return hatch;
    }
}
