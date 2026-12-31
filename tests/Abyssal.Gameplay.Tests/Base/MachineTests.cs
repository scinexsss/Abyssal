using System.Linq;
using Abyssal.Gameplay.Base;
using Xunit;

namespace Abyssal.Gameplay.Tests.Base;

public class MachineTests
{
    private readonly BaseSite _site = new();

    private Reactor Reactor => _site.Find("organic_reactor").Reactor!;

    private Fixture Synthesizer => _site.Find("oxygen_synthesizer");

    [Fact]
    public void ReactorTurnsFuelIntoStoredPowerUntilTheBatteriesAreFull()
    {
        var power = _site.Base.Power.Kilojoules;
        var fuel = Reactor.FuelKilograms;

        _site.Run(60);

        Assert.Equal(_site.Base.Power.Capacity, _site.Base.Power.Kilojoules, 3);
        Assert.Equal((_site.Base.Power.Capacity - power) / 100, fuel - Reactor.FuelKilograms, 3);
        var left = Reactor.FuelKilograms;
        _site.Run(10);
        Assert.Equal(left, Reactor.FuelKilograms, 6);
    }

    [Fact]
    public void SynthesizerUsesPowerToRestoreTheOxygen()
    {
        _site.Run(60);
        var fuel = Reactor.FuelKilograms;
        _site.Base.Air.TakeOxygen(10);

        _site.Run(5);
        Assert.Equal(MachineState.Operating, Synthesizer.State);

        _site.Run(60);
        Assert.Equal(MachineState.Idle, Synthesizer.State);
        Assert.Equal(_site.Base.Air.FullOxygenKilograms, _site.Base.Air.OxygenKilograms, 1);
        Assert.True(Reactor.FuelKilograms < fuel);
    }

    [Fact]
    public void OxygenInTheTilesFollowsTheBaseAir()
    {
        _site.Base.Air.TakeOxygen(50);
        _site.Run(2);

        var inTiles = _site.Base.Structure
            .Where(tile => !_site.Base.WaterLock.Chamber.Contains(tile))
            .Sum(tile => _site.World[tile].MassOf(_site.World.Materials["oxygen"]));
        Assert.Equal(_site.Base.Air.OxygenKilograms, inTiles, 0.5);
    }

    [Fact]
    public void WithoutFuelThePowerRunsOutAndTheSynthesizerStops()
    {
        _site.Base.Air.TakeOxygen(150);
        for (var i = 0; i < 100; i++)
        {
            _site.Base.Air.TakeOxygen(10);
            _site.Run(10);
        }

        Assert.Equal(0, Reactor.FuelKilograms, 6);
        Assert.Equal(0, _site.Base.Power.Kilojoules, 6);
        Assert.Equal(MachineState.Off, Synthesizer.State);
    }

    [Fact]
    public void AWornOutMachineStopsUntilItIsMaintained()
    {
        Synthesizer.Upkeep!.Wear(double.MaxValue);
        _site.Base.Air.TakeOxygen(20);
        _site.Run(5);
        Assert.Equal(MachineState.Broken, Synthesizer.State);

        Synthesizer.Upkeep.Maintain(6);
        _site.Run(1);
        Assert.Equal(MachineState.Operating, Synthesizer.State);
        Assert.InRange(Synthesizer.Upkeep.Condition, 0.99, 1);
    }

    [Fact]
    public void ABaseWithoutAWorkingBatteryHasNoPower()
    {
        foreach (var fixture in _site.Base.Fixtures.Where(fixture => fixture.Battery is not null))
        {
            fixture.Upkeep!.Wear(double.MaxValue);
        }

        _site.Run(1);

        Assert.Equal(0, _site.Base.Power.Kilojoules);
        Assert.Equal(MachineState.Off, Synthesizer.State);
    }

    [Fact]
    public void SeaGrassGrowsBackAfterItIsCut()
    {
        var pot = _site.Find("medium_plant_pot").PlantPot!;
        Assert.Equal(0, pot.Harvest());

        _site.Run(80);
        Assert.Equal(6, pot.Harvest());
        Assert.False(pot.IsGrown);

        _site.Run(241);
        Assert.True(pot.IsGrown);
    }
}
