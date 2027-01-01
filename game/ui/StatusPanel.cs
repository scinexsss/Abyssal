using System;
using System.Linq;
using Abyssal.Gameplay.Base;
using Abyssal.Gameplay.Crew;
using Abyssal.Gameplay.Player;
using Godot;

namespace Abyssal.Ui;

/// <summary>Shows the base's supplies and the character's condition.</summary>
public partial class StatusPanel : PanelContainer
{
    private (StatRow Row, Func<double> Share)[] _shares = [];
    private StatRow _organicMaterial = null!;
    private PlayerState _player = null!;

    public void Setup(ResearchBase researchBase, PlayerState player)
    {
        _player = player;
        _organicMaterial = GetNode<StatRow>("Rows/OrganicMaterial");
        var upkeeps = researchBase.Fixtures.Select(fixture => fixture.Upkeep).OfType<Upkeep>().ToArray();
        _shares =
        [
            (GetNode<StatRow>("Rows/BaseOxygen"),
                () => researchBase.Air.OxygenKilograms / researchBase.Air.FullOxygenKilograms),
            (GetNode<StatRow>("Rows/StoredPower"), () => researchBase.Power.Kilojoules / researchBase.Power.Capacity),
            (GetNode<StatRow>("Rows/WorstMachine"), () => upkeeps.Min(upkeep => upkeep.Condition)),
            (GetNode<StatRow>("Rows/Health"), () => player.Health / CrewMember.FullLevel),
            (GetNode<StatRow>("Rows/Breath"), () => player.Breath / CrewMember.FullLevel),
            (GetNode<StatRow>("Rows/SuitOxygen"), () => player.SuitOxygenShare),
        ];
    }

    public override void _Process(double delta)
    {
        foreach (var (row, share) in _shares)
        {
            row.ShowShare(share());
        }

        _organicMaterial.ShowText($"{_player.OrganicMaterialKilograms:0.#} kg");
    }
}
