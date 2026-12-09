namespace Powerlifting.Core;

/// <summary>
/// The public summary of a lifter's training: what luigi-marino.com/powerlifting shows.
/// Built from the private log; individual sessions, notes and set-by-set history are left out.
/// All weights in kilograms.
/// </summary>
public sealed record PerformanceSummary
{
    public int Version { get; init; } = 1;
    public DateOnly UpdatedOn { get; init; }
    public DateOnly TrainingSince { get; init; }
    public Sex Sex { get; init; }
    public double? BodyweightKg { get; init; }
    public double? EstimatedTotalKg { get; init; }
    public ScoreSet? Scores { get; init; }
    public int SessionsLast12Weeks { get; init; }
    public IReadOnlyList<LiftSummary> Lifts { get; init; } = [];
    public IReadOnlyList<PrEvent> RecentPrs { get; init; } = [];
}

public sealed record ScoreSet(double Dots, double IpfGl, double Wilks);

public sealed record SetSummary(DateOnly Date, double WeightKg, int Reps, double? Rpe);

public sealed record RepPr(int Reps, double WeightKg, DateOnly Date);

/// <summary>Best e1RM over the 3 weeks up to and including this week, for the trend chart.</summary>
public sealed record WeeklyPoint(DateOnly WeekStarting, double EstimatedMaxKg);

public sealed record LiftSummary
{
    public Lift Lift { get; init; }
    public double BestEstimatedMaxKg { get; init; }
    public SetSummary BestSet { get; init; } = default!;
    public double HeaviestWeightKg { get; init; }
    /// <summary>Sets above this many reps were left out of the e1RM.</summary>
    public int MaxRepsForE1rm { get; init; }
    /// <summary>Change in best weekly e1RM over the last 12 weeks compared with the 12 before; null without both.</summary>
    public double? ChangeKg { get; init; }
    public IReadOnlyList<RepPr> RepPrs { get; init; } = [];
    public IReadOnlyList<WeeklyPoint> Trend { get; init; } = [];
}

/// <summary>A set that beat the previous best weight for its rep count.</summary>
public sealed record PrEvent(DateOnly Date, Lift Lift, int Reps, double WeightKg, double PreviousKg);

public static class Performance
{
    /// <summary>Default cap on reps used for e1RM: high-rep AMRAP sets overestimate a single.</summary>
    public const int DefaultMaxRepsForE1rm = 10;

    /// <summary>Trend points are the best e1RM over this many days (3 weeks: one 5/3/1 cycle).</summary>
    public const int TrendWindowDays = 21;

    public static PerformanceSummary Summarise(IEnumerable<LogEntry> log, Sex sex, double? bodyweightKg = null,
        int maxRepsForE1rm = DefaultMaxRepsForE1rm, int recentPrCount = 8)
    {
        var entries = log.Where(e => e.WeightKg > 0 && e.Reps > 0).OrderBy(e => e.Date).ToList();
        if (maxRepsForE1rm is < 1 or > OneRepMax.MaxReps) throw new ArgumentOutOfRangeException(nameof(maxRepsForE1rm));
        if (entries.Count == 0) throw new InvalidOperationException("The log has no sets of squat, bench or deadlift.");

        DateOnly last = entries[^1].Date;
        var lifts = Enum.GetValues<Lift>()
            .Select(l => SummariseLift(entries.Where(e => e.Lift == l).ToList(), l, last, maxRepsForE1rm))
            .OfType<LiftSummary>()
            .ToList();

        double? total = lifts.Count == 3 ? lifts.Sum(l => l.BestEstimatedMaxKg) : null;
        ScoreSet? scores = total is { } t && bodyweightKg is { } bw
            ? new ScoreSet(Math.Round(Scores.Dots(t, bw, sex), 2), Math.Round(Scores.IpfGl(t, bw, sex), 2), Math.Round(Scores.Wilks(t, bw, sex), 2))
            : null;

        return new PerformanceSummary
        {
            UpdatedOn = last,
            TrainingSince = entries[0].Date,
            Sex = sex,
            BodyweightKg = bodyweightKg,
            EstimatedTotalKg = total,
            Scores = scores,
            SessionsLast12Weeks = entries.Where(e => e.Date > last.AddDays(-84)).Select(e => e.Date).Distinct().Count(),
            Lifts = lifts,
            RecentPrs = PrHistory(entries).OrderByDescending(p => p.Date).ThenBy(p => p.Lift).Take(recentPrCount).ToList(),
        };
    }

    /// <summary>Every time a lift's best weight for a rep count went up, oldest first. First-ever sets are not PRs.</summary>
    public static IReadOnlyList<PrEvent> PrHistory(IEnumerable<LogEntry> entries)
    {
        var best = new Dictionary<(Lift, int), double>();
        var events = new List<PrEvent>();
        foreach (var day in entries.OrderBy(e => e.Date).GroupBy(e => e.Date))
        {
            // Only the heaviest set per lift and rep count on a day counts, so warm-up ladders don't make several PRs.
            foreach (var top in day.GroupBy(e => (e.Lift, e.Reps)).Select(g => g.MaxBy(e => e.WeightKg)!))
            {
                var key = (top.Lift, top.Reps);
                if (best.TryGetValue(key, out var previous))
                {
                    if (top.WeightKg > previous + 1e-9)
                    {
                        events.Add(new PrEvent(top.Date, top.Lift, top.Reps, top.WeightKg, previous));
                        best[key] = top.WeightKg;
                    }
                }
                else best[key] = top.WeightKg;
            }
        }
        return events;
    }

    public static DateOnly WeekStart(DateOnly date) => date.AddDays(-(((int)date.DayOfWeek + 6) % 7));

    private static LiftSummary? SummariseLift(List<LogEntry> sets, Lift lift, DateOnly last, int maxReps)
    {
        var estimable = sets.Where(e => e.Reps <= maxReps).ToList();
        var best = TrainingLog.BestSet(estimable, lift);
        if (best is null) return null;

        var weekly = estimable.Where(e => e.EstimatedMax is not null)
            .GroupBy(e => WeekStart(e.Date))
            .Select(g => new WeeklyPoint(g.Key, Math.Round(g.Max(e => e.EstimatedMax!.Value), 1)))
            .OrderBy(p => p.WeekStarting)
            .ToList();

        // A 5/3/1 cycle is 3 weeks of 5s, 3s and 1s, so a single week swings a lot. Each point is the best
        // of the last 3 weeks: one full cycle.
        var trend = weekly
            .Select(p => p with { EstimatedMaxKg = weekly.Where(q => q.WeekStarting > p.WeekStarting.AddDays(-TrendWindowDays) && q.WeekStarting <= p.WeekStarting).Max(q => q.EstimatedMaxKg) })
            .ToList();

        double? Window(int fromDaysAgo, int toDaysAgo)
        {
            var points = trend.Where(p => p.WeekStarting > last.AddDays(-fromDaysAgo) && p.WeekStarting <= last.AddDays(-toDaysAgo)).ToList();
            return points.Count == 0 ? null : points.Max(p => p.EstimatedMaxKg);
        }
        double? recent = Window(84, 0), before = Window(168, 84);

        return new LiftSummary
        {
            Lift = lift,
            BestEstimatedMaxKg = Math.Round(best.EstimatedMax!.Value, 1),
            MaxRepsForE1rm = maxReps,
            BestSet = new SetSummary(best.Date, best.WeightKg, best.Reps, best.Rpe),
            HeaviestWeightKg = sets.Max(e => e.WeightKg),
            ChangeKg = recent is { } r && before is { } b ? Math.Round(r - b, 1) : null,
            RepPrs = TrainingLog.RepRecords(sets).Select(p => new RepPr(p.Reps, p.Entry.WeightKg, p.Entry.Date)).ToList(),
            Trend = trend,
        };
    }
}
