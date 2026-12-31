using Abyssal.Gameplay.Base;
using Abyssal.World;
using Godot;

namespace Abyssal.Base;

/// <summary>
/// Draws the fixtures and hatches of a <see cref="ResearchBase"/>. A fixture's picture is
/// <c>base/art/&lt;id&gt;.svg</c>, stretched over the tiles it takes up.
/// </summary>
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
            AddFixture(fixture);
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

    private void AddFixture(Fixture fixture)
    {
        var texture = GD.Load<Texture2D>($"res://base/art/{fixture.Definition.Id}.svg");
        var area = WorldScale.RectOf(fixture.Area);
        AddChild(new Sprite2D
        {
            Texture = texture,
            Centered = false,
            Position = area.Position,
            Scale = area.Size / texture.GetSize(),
        });
    }

    private HatchView AddHatch(TileArea area)
    {
        var hatch = HatchScene.Instantiate<HatchView>();
        hatch.Position = WorldScale.RectOf(area).Position;
        AddChild(hatch);
        return hatch;
    }
}
