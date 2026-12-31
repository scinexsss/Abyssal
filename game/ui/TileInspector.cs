using System.Text;
using Abyssal.Building;
using Abyssal.Gameplay.Base;
using Abyssal.Simulation.World;
using Godot;

namespace Abyssal.Ui;

/// <summary>Names the fixture and lists what is in the tile under the pointer.</summary>
public partial class TileInspector : PanelContainer
{
    private Label _label = null!;
    private ResearchBase _base = null!;
    private TileWorld _world = null!;
    private TilePressure _pressure = null!;
    private BuildTool _buildTool = null!;
    private TilePosition? _shownTile;
    private long _shownRevision = -1;

    public void Setup(TileWorld world, ResearchBase researchBase, TilePressure pressure, BuildTool buildTool)
    {
        _label = GetNode<Label>("Label");
        _world = world;
        _base = researchBase;
        _pressure = pressure;
        _buildTool = buildTool;
    }

    public override void _Process(double delta)
    {
        var tile = _buildTool.Hovered;
        if (tile == _shownTile && _world.Revision == _shownRevision)
        {
            return;
        }

        _shownTile = tile;
        _shownRevision = _world.Revision;
        Visible = tile is not null;
        if (tile is { } position)
        {
            _label.Text = Describe(position);
            ResetSize();
        }
    }

    private string Describe(TilePosition position)
    {
        var tile = _world[position];
        var text = new StringBuilder();
        if (_base.FixtureAt(position) is { } fixture)
        {
            text.AppendLine(fixture.Definition.Name).AppendLine(fixture.Definition.Description).AppendLine();
        }

        var gasMass = 0f;
        for (var i = 0; i < tile.Count; i++)
        {
            var part = tile[i];
            var material = _world.Materials[part.MaterialIndex];
            if (material.Phase == MaterialPhase.Gas)
            {
                gasMass += part.Mass;
            }
            else
            {
                text.AppendLine($"{Percent(part.Mass / material.Density)} {material.Name} ({part.Mass:N0} kg)");
            }
        }

        // Every gas spreads through the same space, so gases are listed as a share of the gas by mass.
        var open = tile.OpenFraction(_world.Materials);
        if (open >= 0.005f)
        {
            text.AppendLine($"{Percent(open)} {(gasMass > 0 ? "Gas" : "Empty")}");
        }

        for (var i = 0; i < tile.Count; i++)
        {
            var part = tile[i];
            var material = _world.Materials[part.MaterialIndex];
            if (material.Phase == MaterialPhase.Gas)
            {
                text.AppendLine($"    {Percent(part.Mass / gasMass)} {material.Name} ({part.Mass * 1000:N0} g)");
            }
        }

        if (_pressure.At(position) is { } pressure)
        {
            text.AppendLine($"Pressure {pressure:N0} kPa");
        }

        return text.ToString().TrimEnd();
    }

    private static string Percent(float fraction) => $"{fraction * 100:0}%";
}
