using Powerlifting.Core;

namespace Powerlifting.Core.Tests;

public class TrainingLogTests
{
    private static LogEntry Set(string date, Lift lift, double kg, int reps, double? rpe = null, string? notes = null) =>
        new() { Date = DateOnly.Parse(date), Lift = lift, WeightKg = kg, Reps = reps, Rpe = rpe, Notes = notes };

    private static readonly LogEntry[] Sample =
    [
        Set("2026-11-02", Lift.Squat, 180, 5, 8),
        Set("2026-11-09", Lift.Squat, 185, 5, 8.5),
        Set("2026-11-09", Lift.Squat, 200, 1, 7),
        Set("2026-11-03", Lift.Bench, 120, 5, 8),
        Set("2026-11-04", Lift.Deadlift, 220, 3, 8),
    ];

    [Fact]
    public void RepRecords_KeepHeaviestPerRepCount()
    {
        var squatFives = TrainingLog.RepRecords(Sample).Single(r => r.Lift == Lift.Squat && r.Reps == 5);
        Assert.Equal(185, squatFives.Entry.WeightKg);
    }

    [Fact]
    public void BestSet_UsesEstimatedMax_NotRawWeight()
    {
        // 185 x 5 @ 8.5 (~ 218 e1RM) beats 200 x 1 @ 7 (~ 217 e1RM).
        var best = TrainingLog.BestSet(Sample, Lift.Squat)!;
        Assert.Equal(185, best.WeightKg);
    }

    [Fact]
    public void EstimatedTotal_NeedsAllThreeLifts()
    {
        Assert.Null(TrainingLog.EstimatedTotal(Sample.Where(e => e.Lift != Lift.Bench)));
        Assert.NotNull(TrainingLog.EstimatedTotal(Sample));
    }

    [Fact]
    public void Trend_IsOnePointPerDay_OldestFirst()
    {
        var trend = TrainingLog.Trend(Sample, Lift.Squat);
        Assert.Equal(2, trend.Count);
        Assert.True(trend[0].Date < trend[1].Date);
    }

    [Fact]
    public void Csv_QuotesNotesAndBlocksFormulas()
    {
        string csv = TrainingLog.ToCsv([Set("2026-11-02", Lift.Bench, 100, 3, null, "=HYPERLINK(\"x\"), pause")]);
        Assert.Contains("\"'=HYPERLINK(\"\"x\"\"), pause\"", csv);
        Assert.StartsWith("date,lift,", csv);
    }
}
