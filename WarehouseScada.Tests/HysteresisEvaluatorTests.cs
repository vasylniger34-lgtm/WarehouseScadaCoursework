using WarehouseScada.Core.Control;

namespace WarehouseScada.Tests;

public class HysteresisEvaluatorTests
{
    [Theory]
    [InlineData(false, 649.9, false)]
    [InlineData(false, 650.0, true)]
    [InlineData(true, 600.0, true)]
    [InlineData(true, 550.0, false)]
    [InlineData(true, 550.1, true)]
    public void Evaluate_OnWhenAbove_RespectsDeadband(bool current, double value, bool expected)
    {
        bool actual = HysteresisEvaluator.Evaluate(current, value, onLevel: 650, offLevel: 550, onWhenAbove: true);
        Assert.Equal(expected, actual);
    }

    [Theory]
    [InlineData(false, 85.0, true)]
    [InlineData(false, 86.0, false)]
    [InlineData(true, 90.0, true)]
    [InlineData(true, 92.0, false)]
    public void Evaluate_OnWhenBelow_RespectsDeadband(bool current, double value, bool expected)
    {
        bool actual = HysteresisEvaluator.Evaluate(current, value, onLevel: 85, offLevel: 92, onWhenAbove: false);
        Assert.Equal(expected, actual);
    }

    [Fact]
    public void ValidateSetpoints_RejectsInvertedOrOutOfRange()
    {
        var (ok1, _) = HysteresisEvaluator.ValidateSetpoints(500, 600, onWhenAbove: true, 300, 1500);
        var (ok2, _) = HysteresisEvaluator.ValidateSetpoints(2000, 500, onWhenAbove: true, 300, 1500);
        var (ok3, _) = HysteresisEvaluator.ValidateSetpoints(700, 600, onWhenAbove: true, 300, 1500);

        Assert.False(ok1);
        Assert.False(ok2);
        Assert.True(ok3);
    }
}
