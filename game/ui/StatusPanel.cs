using System;
using System.Collections.Generic;
using System.Linq;
using Abyssal.Gameplay.Base;
using Abyssal.Gameplay.Crew;
using Abyssal.Gameplay.Player;
using Godot;

namespace Abyssal.Ui;

/// <summary>Shows the base's supplies and the character's condition.</summary>
public partial class StatusPanel : PanelContainer
{
    // At or below this share, a value is shown as a warning.
    private const double LowShare = 0.3;

    private static readonly Color LowTint = new(1, 0.55f, 0.35f);

    private readonly List<(Label Label, Func<double> Share)> _shares = [];
    private Label _organicMaterial = null!;
    private PlayerState _player = null!;

    public void Setup(ResearchBase researchBase, PlayerState player)
    {
        _player = player;
        var upkeeps = researchBase.Fixtures.Select(fixture => fixture.Upkeep).OfType<Upkeep>().ToArray();
        AddShare("Base oxygen", () => researchBase.Air.OxygenKilograms / researchBase.Air.FullOxygenKilograms);
        AddShare("Stored power", () => researchBase.Power.Kilojoules / researchBase.Power.Capacity);
        AddShare("Worst machine", () => upkeeps.Min(upkeep => upkeep.Condition));
        AddShare("Health", () => player.Health / CrewMember.FullLevel);
        AddShare("Breath", () => player.Breath / CrewMember.FullLevel);
        AddShare("Suit oxygen", () => player.SuitOxygenShare);
        _organicMaterial = AddRow("Organic material");
    }

    public override void _Process(double delta)
    {
        foreach (var (label, share) in _shares)
        {
            var value = share();
            label.Text = value.ToString("0%");
            label.SelfModulate = value <= LowShare ? LowTint : Colors.White;
        }

        _organicMaterial.Text = $"{_player.OrganicMaterialKilograms:0.#} kg";
    }

    private void AddShare(string name, Func<double> share) => _shares.Add((AddRow(name), share));

    private Label AddRow(string name)
    {
        var values = GetNode<Container>("Values");
        var label = new Label { HorizontalAlignment = HorizontalAlignment.Right, SizeFlagsHorizontal = SizeFlags.ExpandFill };
        values.AddChild(new Label { Text = name });
        values.AddChild(label);
        return label;
    }
}
