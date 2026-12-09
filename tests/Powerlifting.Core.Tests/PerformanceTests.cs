using Powerlifting.Core;

namespace Powerlifting.Core.Tests;

public class PerformanceTests
{
    private static LogEntry Set(string date, Lift lift, double kg, int reps, double? rpe = null) =>
        new() { Date = DateOnly.Parse(date), Lift = lift, WeightKg = kg, Reps = reps, Rpe = rpe };

    private static readonly LogEntry[] Log =
    [
        Set("2026-06-01", Lift.Squat, 150, 5), Set("2026-06-01", Lift.Squat, 160, 5),
        Set("2026-06-03", Lift.Bench, 100, 5),
        Set("2026-06-05", Lift.Deadlift, 180, 5),
        Set("2026-10-05", Lift.Squat, 170, 5),
        Set("2026-10-05", Lift.Squat, 120, 15), // high-rep AMRAP: rep PR, but no e1RM
        Set("2026-10-07", Lift.Bench, 105, 5),
        Set("2026-10-09", Lift.Deadlift, 200, 3),
    ];

    [Fact]
    public void Summary_HasBestE1rmTotalAndDates()
    {
        var s = Performance.Summarise(Log, Sex.Male);
        Assert.Equal(new DateOnly(2026, 10, 9), s.UpdatedOn);
        Assert.Equal(new DateOnly(2026, 6, 1), s.TrainingSince);
        Assert.Equal(3, s.Lifts.Count);
        Assert.Equal(s.Lifts.Sum(l => l.BestEstimatedMaxKg), s.EstimatedTotalKg!.Value, 6);
        Assert.Null(s.Scores); // no bodyweight given
    }

    [Fact]
    public void Summary_WithBodyweight_HasScores()
    {
        var s = Performance.Summarise(Log, Sex.Male, bodyweightKg: 90);
        Assert.NotNull(s.Scores);
        Assert.Equal(Scores.Dots(s.EstimatedTotalKg!.Value, 90, Sex.Male), s.Scores!.Dots, 2);
    }

    [Fact]
    public void HighRepSets_CountAsRepPrsButNotE1rm()
    {
        var squat = Performance.Summarise(Log, Sex.Male).Lifts.Single(l => l.Lift == Lift.Squat);
        Assert.Contains(squat.RepPrs, p => p.Reps == 15 && p.WeightKg == 120);
        Assert.Equal(170, squat.BestSet.WeightKg);
    }

    [Fact]
    public void SetsAboveRepCap_AreLeftOutOfE1rm()
    {
        var log = new[] { Set("2026-10-01", Lift.Bench, 100, 10), Set("2026-10-08", Lift.Bench, 120, 3) };
        var capped = Performance.Summarise(log, Sex.Male, maxRepsForE1rm: 5).Lifts.Single();
        var uncapped = Performance.Summarise(log, Sex.Male, maxRepsForE1rm: 10).Lifts.Single();
        Assert.Equal(120, capped.BestSet.WeightKg);
        Assert.Equal(100, uncapped.BestSet.WeightKg);
        Assert.Equal(120, capped.HeaviestWeightKg);
    }

    [Fact]
    public void PrHistory_SkipsFirstEverSetAndWarmUps()
    {
        var prs = Performance.PrHistory(Log);
        // Squat 5s: 160 (first day's top set, not a PR) -> 170 is a PR. Bench 5s: 100 -> 105.
        Assert.Equal(2, prs.Count);
        Assert.Contains(prs, p => p.Lift == Lift.Squat && p.WeightKg == 170 && p.PreviousKg == 160);
    }

    [Fact]
    public void Trend_IsWeekly()
    {
        var squat = Performance.Summarise(Log, Sex.Male).Lifts.Single(l => l.Lift == Lift.Squat);
        Assert.All(squat.Trend, p => Assert.Equal(DayOfWeek.Monday, p.WeekStarting.DayOfWeek));
        Assert.Equal(2, squat.Trend.Count);
    }

    [Fact]
    public void Trend_IsBestOfLastThreeWeeks()
    {
        var log = new[]
        {
            Set("2026-11-02", Lift.Bench, 120, 1), Set("2026-11-09", Lift.Bench, 90, 5),
            Set("2026-11-16", Lift.Bench, 90, 5), Set("2026-11-23", Lift.Bench, 90, 5),
        };
        var trend = Performance.Summarise(log, Sex.Male).Lifts.Single().Trend;
        Assert.Equal([120, 120, 120, Math.Round(OneRepMax.Estimate(90, 5), 1)], trend.Select(p => p.EstimatedMaxKg));
    }

    [Fact]
    public void Change_ComparesLast12WeeksWithThe12Before()
    {
        var log = new[]
        {
            Set("2026-07-01", Lift.Bench, 100, 5), Set("2026-10-01", Lift.Bench, 105, 5), Set("2026-10-02", Lift.Squat, 1, 1),
        };
        var bench = Performance.Summarise(log, Sex.Male).Lifts.Single(l => l.Lift == Lift.Bench);
        Assert.Equal(Math.Round(OneRepMax.Estimate(105, 5) , 1) - Math.Round(OneRepMax.Estimate(100, 5), 1), bench.ChangeKg!.Value, 1);
    }
}
