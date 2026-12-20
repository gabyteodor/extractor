using NUnit.Framework;
using ElementalSynthesis.Core;
using ElementalSynthesis.Application.Services;

namespace ElementalSynthesis.Application.Tests;

public class ImplementedFeaturesTests
{
    [Test]
    public void GameStateService_TryUpgradeAtomAcceleratorTime_UpdatesComponent()
    {
        var state = new GameStateService { Money = 100 };
        var aa = new AtomAcceleratorComponent((0, 0));
        state.Grid.TryPlace(aa);

        Assert.That(state.TryUpgradeAtomAcceleratorTime(out var error), Is.True);
        Assert.That(error, Is.Null);
        Assert.That(aa.TimeReductionLevel, Is.EqualTo(1));
    }

    [Test]
    public void GameStateService_TryConfigureRotator_UpdatesDirection()
    {
        var state = new GameStateService();
        var rotator = new RotatorComponent((0, 0));
        state.Grid.TryPlace(rotator);

        Assert.That(state.TryConfigureRotator((0, 0), "counterclockwise", out var error), Is.True);
        Assert.That(error, Is.Null);
        Assert.That(rotator.Direction, Is.EqualTo("counterclockwise"));
    }
}
