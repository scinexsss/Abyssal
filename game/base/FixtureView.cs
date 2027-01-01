using Abyssal.Gameplay.Base;
using Abyssal.World;
using Godot;

namespace Abyssal.Base;

/// <summary>
/// Draws one fixture with the scene <c>base/fixtures/&lt;id&gt;.tscn</c>, whose origin is its lower left
/// corner. One without a scene still shows a placeholder: <c>base/art/&lt;id&gt;.svg</c>, stretched over the
/// tiles it takes up, which goes dark when the machine is down. A placeholder plant pot also has
/// <c>&lt;id&gt;_plants.svg</c>, which rises from behind it.
/// </summary>
public partial class FixtureView : Node2D
{
    private static readonly Color DownTint = new(0.4f, 0.42f, 0.45f);

    // Cut plants still show as stubble.
    private const float LeastPlantHeight = 0.45f;

    private readonly Fixture _fixture;
    private readonly Sprite2D? _plants;
    private readonly MachineArt? _machine;

    public FixtureView(Fixture fixture)
    {
        _fixture = fixture;
        var area = WorldScale.RectOf(fixture.Area);
        Position = new Vector2(area.Position.X, area.End.Y);
        var scene = $"res://base/fixtures/{fixture.Definition.Id}.tscn";
        if (ResourceLoader.Exists(scene))
        {
            var art = GD.Load<PackedScene>(scene).Instantiate<Node2D>();
            _machine = art as MachineArt;
            AddChild(art);
            return;
        }

        Material = GD.Load<Material>("res://lighting/lit.tres");
        if (fixture.PlantPot is not null)
        {
            _plants = AddPicture($"{fixture.Definition.Id}_plants", area.Size);
        }

        AddPicture(fixture.Definition.Id, area.Size);
    }

    public override void _Process(double delta)
    {
        if (_machine is not null && _fixture.State is { } state)
        {
            _machine.Show(state, delta);
            return;
        }

        Modulate = _fixture.State is MachineState.Off or MachineState.Broken ? DownTint : Colors.White;
        if (_plants is not null && _fixture.PlantPot is { } pot)
        {
            var height = Mathf.Lerp(LeastPlantHeight, 1, (float)pot.Growth);
            _plants.Scale = _plants.Scale with { Y = _plants.Scale.X * height };
        }
    }

    /// <summary>Adds a picture that stands on the bottom of the fixture and scales up from there.</summary>
    private Sprite2D AddPicture(string name, Vector2 size)
    {
        var texture = GD.Load<Texture2D>($"res://base/art/{name}.svg");
        var picture = new Sprite2D
        {
            Texture = texture,
            UseParentMaterial = true,
            Centered = false,
            Offset = new Vector2(0, -texture.GetHeight()),
            Scale = size / texture.GetSize(),
        };
        AddChild(picture);
        return picture;
    }
}
