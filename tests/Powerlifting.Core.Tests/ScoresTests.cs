using Powerlifting.Core;

namespace Powerlifting.Core.Tests;

public class ScoresTests
{
    [Fact]
    public void WilksCoefficient_MatchesPublishedTable() =>
        // Published men's Wilks table: 100.0 kg -> 0.6086 (to 4 d.p., within rounding).
        Assert.Equal(0.6086, Scores.WilksCoefficient(100, Sex.Male), 3);

    [Fact]
    public void Dots_100kgMan700Total_IsAbout431() =>
        Assert.InRange(Scores.Dots(700, 100, Sex.Male), 430, 432);

    [Fact]
    public void Scores_ScaleLinearlyWithTotal()
    {
        Assert.Equal(2 * Scores.Dots(300, 75, Sex.Female), Scores.Dots(600, 75, Sex.Female), 6);
        Assert.Equal(2 * Scores.IpfGl(300, 75, Sex.Female), Scores.IpfGl(600, 75, Sex.Female), 6);
    }

    [Fact]
    public void HeavierLifter_SameTotal_ScoresLower()
    {
        Assert.True(Scores.Dots(600, 74, Sex.Male) > Scores.Dots(600, 105, Sex.Male));
        Assert.True(Scores.Wilks(600, 74, Sex.Male) > Scores.Wilks(600, 105, Sex.Male));
        Assert.True(Scores.IpfGl(600, 74, Sex.Male) > Scores.IpfGl(600, 105, Sex.Male));
    }

    [Fact]
    public void Dots_ClampsBodyweightOutsideRange() =>
        Assert.Equal(Scores.Dots(800, 210, Sex.Male), Scores.Dots(800, 250, Sex.Male), 9);

    [Fact]
    public void IpfGl_EquippedTotal_ScoresLowerThanRaw() =>
        Assert.True(Scores.IpfGl(700, 93, Sex.Male, Equipment.SinglePly) < Scores.IpfGl(700, 93, Sex.Male));

    [Fact]
    public void IpfGl_Under35kg_IsZero() =>
        Assert.Equal(0, Scores.IpfGl(200, 34, Sex.Female));

    [Fact]
    public void NegativeTotal_Throws() =>
        Assert.Throws<ArgumentOutOfRangeException>(() => Scores.Dots(-1, 80, Sex.Male));
}
