using System.Globalization;
using System.Text;

namespace Powerlifting.Core;

public enum Lift { Squat, Bench, Deadlift }

/// <summary>One logged set. Weights are always kilograms.</summary>
public sealed record LogEntry
{
    public Guid Id { get; init; } = Guid.NewGuid();
    public DateOnly Date { get; init; }
    public Lift Lift { get; init; }
    public double WeightKg { get; init; }
    public int Reps { get; init; }
    public double? Rpe { get; init; }
    public string? Notes { get; init; }

    /// <summary>
    /// e1RM for this set. A set with no RPE is treated as RPE 10 (to failure), so in a 5/3/1-style log the
    /// best estimate comes from the AMRAP sets. Sets over 12 reps are too far from a single to estimate: null.
    /// </summary>
    public double? EstimatedMax => Reps <= OneRepMax.MaxReps && WeightKg > 0
        ? OneRepMax.Estimate(WeightKg, Reps, Rpe ?? OneRepMax.MaxRpe)
        : null;
}

public sealed record PersonalRecord(Lift Lift, int Reps, LogEntry Entry);

public sealed record TrendPoint(DateOnly Date, double EstimatedMax);

/// <summary>Queries over a list of logged sets: PRs, best e1RM and trends.</summary>
public static class TrainingLog
{
    /// <summary>Heaviest weight for each rep count, per lift. The earliest set wins a tie.</summary>
    public static IReadOnlyList<PersonalRecord> RepRecords(IEnumerable<LogEntry> entries) =>
        entries
            .GroupBy(e => (e.Lift, e.Reps))
            .Select(g => new PersonalRecord(g.Key.Lift, g.Key.Reps,
                g.OrderByDescending(e => e.WeightKg).ThenBy(e => e.Date).First()))
            .OrderBy(r => r.Lift).ThenBy(r => r.Reps)
            .ToList();

    /// <summary>The set with the highest e1RM for a lift, or null if none are logged.</summary>
    public static LogEntry? BestSet(IEnumerable<LogEntry> entries, Lift lift) =>
        entries.Where(e => e.Lift == lift && e.EstimatedMax is not null)
            .OrderByDescending(e => e.EstimatedMax).ThenBy(e => e.Date)
            .FirstOrDefault();

    /// <summary>Sum of the best e1RM of the three lifts; null until all three are logged.</summary>
    public static double? EstimatedTotal(IEnumerable<LogEntry> entries)
    {
        var list = entries as IReadOnlyCollection<LogEntry> ?? entries.ToList();
        double total = 0;
        foreach (var lift in Enum.GetValues<Lift>())
        {
            var best = BestSet(list, lift);
            if (best is null) return null;
            total += best.EstimatedMax!.Value;
        }
        return total;
    }

    /// <summary>Best e1RM per day for one lift, oldest first, for charting.</summary>
    public static IReadOnlyList<TrendPoint> Trend(IEnumerable<LogEntry> entries, Lift lift) =>
        entries.Where(e => e.Lift == lift && e.EstimatedMax is not null)
            .GroupBy(e => e.Date)
            .Select(g => new TrendPoint(g.Key, g.Max(e => e.EstimatedMax!.Value)))
            .OrderBy(p => p.Date)
            .ToList();

    public static string ToCsv(IEnumerable<LogEntry> entries)
    {
        var sb = new StringBuilder("date,lift,weight_kg,reps,rpe,e1rm_kg,notes\n");
        foreach (var e in entries.OrderBy(e => e.Date).ThenBy(e => e.Lift))
        {
            sb.Append(CultureInfo.InvariantCulture, $"{e.Date:yyyy-MM-dd},{e.Lift},{e.WeightKg},{e.Reps},{e.Rpe},{(e.EstimatedMax is { } m ? Math.Round(m, 1) : null)},");
            sb.Append(Escape(e.Notes)).Append('\n');
        }
        return sb.ToString();
    }

    private static string Escape(string? value)
    {
        if (string.IsNullOrEmpty(value)) return "";
        // Quote fields with separators, and neutralise leading formula characters for spreadsheets.
        string safe = "=+-@".Contains(value[0]) ? "'" + value : value;
        return safe.IndexOfAny([',', '"', '\n', '\r']) >= 0 ? $"\"{safe.Replace("\"", "\"\"")}\"" : safe;
    }
}
