using Abyssal.Gameplay.Base;
using Abyssal.Gameplay.Crew;
using Abyssal.Gameplay.Player;
using Abyssal.Gameplay.Tests.Base;
using Abyssal.Simulation.World;
using Xunit;

namespace Abyssal.Gameplay.Tests.Player;

public class PlayerStateTests
{
    private readonly BaseSite _site = new();
    private readonly PlayerState _player;

    public PlayerStateTests() => _player = new PlayerState(
        PlayerSettings.Load(), CrewDefinitions.LoadDefault(), _site.World, _site.World.Materials["oxygen"], _site.Base);

    private TilePosition Outside => new(_site.Find("oxygen_refill_station").Area.X, _site.Find("oxygen_refill_station").Area.Y);

    [Fact]
    public void BreathesTheAirOfTheBase()
    {
        var before = _site.Base.Air.OxygenKilograms;

        Run(_site.Base.PlayerStart, 60);

        Assert.Equal(before - 3, _site.Base.Air.OxygenKilograms, 3);
        Assert.Equal(100, _player.Breath);
    }

    [Fact]
    public void ASuitGivesTwoMinutesUnderwater()
    {
        _player.PutOnSuit();

        Run(Outside, 119);
        Assert.Equal(100, _player.Breath);
        Run(Outside, 11);
        Assert.Equal(0, _player.SuitOxygenKilograms, 6);
        Assert.InRange(_player.Breath, 88, 92);
    }

    [Fact]
    public void TheRefillStationUsesPowerToFillTheSuit()
    {
        _player.PutOnSuit();
        Run(Outside, 60);
        var power = _site.Base.Power.Kilojoules;

        _player.RefillSuit(_site.Find("oxygen_refill_station").Definition.SuitRefill!, 10);

        Assert.Equal(1, _player.SuitOxygenShare, 6);
        Assert.Equal(power - 60, _site.Base.Power.Kilojoules, 3);
    }

    [Fact]
    public void HangingUpASuitRefillsItFromTheBase()
    {
        _player.PutOnSuit();
        Run(Outside, 60);
        var before = _site.Base.Air.OxygenKilograms;

        _player.TakeOffSuit();

        Assert.Equal(1, _player.SuitOxygenShare, 6);
        Assert.Equal(before - 3, _site.Base.Air.OxygenKilograms, 6);
    }

    [Fact]
    public void WithoutAirTheCharacterCollapsesAndRecovers()
    {
        var collapses = 0;
        _player.Collapsed += () => collapses++;

        Run(Outside, 140);
        Assert.Equal(0, _player.Breath);
        Assert.InRange(_player.Health, 1, 50);
        Assert.Equal(0, collapses);

        Run(Outside, 12);
        Assert.Equal(1, collapses);
        Assert.InRange(_player.Health, 99, 100);
    }

    [Fact]
    public void ThinAirCannotBeBreathed()
    {
        _site.Base.Air.TakeOxygen(_site.Base.Air.OxygenKilograms * 0.8);

        Run(_site.Base.PlayerStart, 10);

        Assert.InRange(_player.Breath, 89, 91);
    }

    [Fact]
    public void CutSeaGrassFuelsTheReactor()
    {
        var pot = _site.Find("medium_plant_pot").PlantPot!;
        var reactor = _site.Find("organic_reactor").Reactor!;
        _site.Run(80);
        var fuel = reactor.FuelKilograms;

        _player.Harvest(pot);
        Assert.Equal(6, _player.OrganicMaterialKilograms);

        _player.Refuel(reactor);
        Assert.Equal(0, _player.OrganicMaterialKilograms);
        Assert.Equal(fuel + 6, reactor.FuelKilograms, 6);
    }

    private void Run(TilePosition position, int seconds)
    {
        for (var i = 0; i < seconds; i++)
        {
            _player.Advance(position, 1);
        }
    }
}
