using Powerlifting.Core;

namespace Powerlifting.Core.Tests;

public class OneRepMaxTests
{
    [Fact]
    public void SingleAtRpe10_IsTheOneRepMax() =>
        Assert.Equal(200, OneRepMax.Estimate(200, 1, 10), 6);

    [Theory]
    [InlineData(1, 10, 1.000)]
    [InlineData(5, 10, 0.863)]
    [InlineData(1, 8, 0.922)]   // 1 @ 8 is the same effort as 3 @ 10
    [InlineData(3, 8.5, 0.8775)] // half steps interpolate between whole reps
    [InlineData(12, 6, 0.574)]
    public void PercentOf1Rm_FollowsRpeChart(int reps, double rpe, double expected) =>
        Assert.Equal(expected, OneRepMax.PercentOf1Rm(reps, rpe), 4);

    [Fact]
    public void LowerRpe_GivesHigherEstimate() =>
        Assert.True(OneRepMax.Estimate(180, 5, 7) > OneRepMax.Estimate(180, 5, 9));

    [Fact]
    public void TargetWeight_IsInverseOfEstimate()
    {
        double e1rm = OneRepMax.Estimate(150, 4, 8.5);
        Assert.Equal(150, OneRepMax.TargetWeight(e1rm, 4, 8.5), 6);
    }

    [Theory]
    [InlineData(OneRepMaxFormula.Epley, 100, 10, 133.333)]
    [InlineData(OneRepMaxFormula.Brzycki, 100, 10, 133.333)]
    public void ClassicFormulas_MatchPublishedForms(OneRepMaxFormula formula, double w, int reps, double expected) =>
        Assert.Equal(expected, OneRepMax.Estimate(w, reps, 10, formula), 2);

    [Theory]
    [InlineData(0, 5, 8)]
    [InlineData(100, 0, 8)]
    [InlineData(100, 13, 8)]
    [InlineData(100, 5, 5.5)]
    [InlineData(100, 5, 8.3)]
    public void InvalidInput_Throws(double w, int reps, double rpe) =>
        Assert.Throws<ArgumentOutOfRangeException>(() => OneRepMax.Estimate(w, reps, rpe));
}
