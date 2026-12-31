using System.Linq;
using Abyssal.Gameplay.Base;
using Xunit;

namespace Abyssal.Gameplay.Tests.Base;

public class WaterLockTests
{
    private const double Step = 1 / 60.0;

    private readonly BaseSite _site = new();

    private WaterLock Lock => _site.Base.WaterLock;

    [Fact]
    public void FloodsAndDrainsWithoutLosingAir()
    {
        var before = _site.MassIn(Lock.Chamber, "oxygen");

        Cycle();
        Assert.Equal(WaterLockState.Flooded, Lock.State);
        Assert.Equal(0, _site.MassIn(Lock.Chamber, "oxygen"));
        Assert.Equal(1025f * Lock.Chamber.Tiles().Count(), _site.MassIn(Lock.Chamber, "seawater"));

        Cycle();
        Assert.Equal(WaterLockState.Dry, Lock.State);
        Assert.Equal(before, _site.MassIn(Lock.Chamber, "oxygen"));
        Assert.Equal(0, _site.MassIn(Lock.Chamber, "seawater"));
    }

    [Fact]
    public void NeverOpensBothHatches()
    {
        for (var cycle = 0; cycle < 2; cycle++)
        {
            Assert.True(Lock.TryCycle());
            while (Lock.State is WaterLockState.Filling or WaterLockState.Draining)
            {
                Assert.False(Lock.IsInnerHatchOpen || Lock.IsOuterHatchOpen);
                Assert.False(Lock.TryCycle());
                _site.Base.Advance(Step);
            }

            Assert.NotEqual(Lock.IsInnerHatchOpen, Lock.IsOuterHatchOpen);
        }
    }

    [Fact]
    public void FillsFromTheBottomUp()
    {
        Lock.TryCycle();
        for (var elapsed = 0.0; elapsed < 2; elapsed += Step)
        {
            _site.Base.Advance(Step);
        }

        var top = Lock.Chamber with { Height = 1 };
        var bottom = top with { Y = Lock.Chamber.Bottom - 1 };
        Assert.Equal(0, _site.MassIn(top, "seawater"));
        Assert.Equal(1025f * bottom.Width, _site.MassIn(bottom, "seawater"));
    }

    private void Cycle()
    {
        Assert.True(Lock.TryCycle());
        while (Lock.State is WaterLockState.Filling or WaterLockState.Draining)
        {
            _site.Base.Advance(Step);
        }
    }
}
