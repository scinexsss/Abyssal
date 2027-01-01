using System.Collections.Generic;
using Abyssal.Gameplay.Base;
using Abyssal.World;
using Godot;

namespace Abyssal.Base;

/// <summary>
/// Draws the fixtures and hatches of a <see cref="ResearchBase"/>. Each fixture has a scene,
/// <c>base/fixtures/&lt;id&gt;.tscn</c>, whose origin is the fixture's lower left corner.
/// </summary>
public partial class BaseView : Node2D
{
    private readonly List<(Fixture Fixture, FixtureArt Art)> _changing = [];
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

    public override void _Process(double delta)
    {
        foreach (var (fixture, art) in _changing)
        {
            art.Show(fixture, delta);
        }
    }

    public override void _PhysicsProcess(double delta)
    {
        _innerHatch.IsOpen = _waterLock.IsInnerHatchOpen;
        _outerHatch.IsOpen = _waterLock.IsOuterHatchOpen;
    }

    private void AddFixture(Fixture fixture)
    {
        var area = WorldScale.RectOf(fixture.Area);
        var art = GD.Load<PackedScene>($"res://base/fixtures/{fixture.Definition.Id}.tscn").Instantiate<Node2D>();
        art.Position = new Vector2(area.Position.X, area.End.Y);
        AddChild(art);
        if (art is LadderArt ladder)
        {
            ladder.Show(fixture.Area.Height);
        }

        if (art is FixtureArt changing)
        {
            _changing.Add((fixture, changing));
        }
    }

    private HatchView AddHatch(TileArea area)
    {
        var hatch = HatchScene.Instantiate<HatchView>();
        hatch.Position = WorldScale.RectOf(area).Position;
        AddChild(hatch);
        return hatch;
    }
}
