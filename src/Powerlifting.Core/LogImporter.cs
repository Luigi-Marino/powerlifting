using System.Globalization;

namespace Powerlifting.Core;

public sealed record ImportOptions
{
    /// <summary>Unit of the weight column when the file doesn't say. Headers like "Weight (lb)" override it.</summary>
    public WeightUnit DefaultUnit { get; init; } = WeightUnit.Kg;

    /// <summary>Exact date format, e.g. "dd/MM/yyyy". When null, ISO and then UK formats are tried.</summary>
    public string? DateFormat { get; init; }
}

public sealed record ImportResult(IReadOnlyList<LogEntry> Entries, int RowsRead, IReadOnlyDictionary<string, int> SkippedExercises, IReadOnlyList<string> Problems);

/// <summary>
/// Reads a workout-app CSV export (one row per set) into log entries for the three competition lifts.
/// Columns are found by header name, so the same importer handles most apps' exports.
/// </summary>
public static class LogImporter
{
    private static readonly string[] DateHeaders = ["date", "workout date", "day", "start time", "datetime"];
    private static readonly string[] ExerciseHeaders = ["exercise", "exercise name", "lift", "movement", "name"];
    private static readonly string[] WeightHeaders = ["weight", "load", "weight (kg)", "weight (kgs)", "weight (lb)", "weight (lbs)", "weight_kg", "weight_lb", "weight_lbs"];
    private static readonly string[] RepsHeaders = ["reps", "repetitions", "rep", "reps done", "completed reps"];
    private static readonly string[] RpeHeaders = ["rpe"];
    private static readonly string[] UnitHeaders = ["unit", "units", "weight unit"];

    private static readonly string[] DateFormats =
    [
        "yyyy-MM-dd", "yyyy-MM-dd HH:mm:ss", "yyyy-MM-dd HH:mm", "yyyy-MM-ddTHH:mm:ss", "yyyy-MM-ddTHH:mm:ssZ", "yyyy-MM-ddTHH:mm:ss.fffZ",
        "dd/MM/yyyy", "dd/MM/yyyy HH:mm", "dd/MM/yyyy HH:mm:ss", "d/M/yyyy", "dd MMM yyyy", "d MMM yyyy", "MMM d, yyyy",
    ];

    public static ImportResult Import(TextReader csv, ImportOptions? options = null)
    {
        options ??= new ImportOptions();
        var all = Csv.Parse(csv).ToList();
        if (all.Count == 0) throw new FormatException("The file is empty.");
        if (all[0][0].Trim().Trim('\uFEFF').Equals("Five3One", StringComparison.OrdinalIgnoreCase))
            return ImportFive3One(all, options);

        using var rows = ((IEnumerable<IReadOnlyList<string>>)all).GetEnumerator();
        rows.MoveNext();

        var header = rows.Current.Select(h => h.Trim().Trim('﻿').ToLowerInvariant()).ToList();
        int date = Find(header, DateHeaders, "date");
        int exercise = Find(header, ExerciseHeaders, "exercise");
        int weight = Find(header, WeightHeaders, "weight");
        int reps = Find(header, RepsHeaders, "reps");
        int rpe = FindOptional(header, RpeHeaders);
        int unitCol = FindOptional(header, UnitHeaders);
        WeightUnit headerUnit = header[weight].Contains("lb") ? WeightUnit.Lb
            : header[weight].Contains("kg") ? WeightUnit.Kg
            : options.DefaultUnit;

        var entries = new List<LogEntry>();
        var skipped = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        var problems = new List<string>();
        int line = 1, read = 0;

        while (rows.MoveNext())
        {
            line++;
            var row = rows.Current;
            read++;
            string name = Cell(row, exercise);
            if (MatchLift(name) is not { } lift)
            {
                if (name.Length > 0) skipped[name] = skipped.GetValueOrDefault(name) + 1;
                continue;
            }

            if (!TryDate(Cell(row, date), options.DateFormat, out var day)) { problems.Add($"Line {line}: can't read date '{Cell(row, date)}'."); continue; }
            if (!TryNumber(Cell(row, weight), out var w) || w <= 0) continue; // Bodyweight or blank sets don't count.
            if (!TryNumber(Cell(row, reps), out var r) || r < 1 || r != Math.Floor(r)) continue;

            var unit = headerUnit;
            if (unitCol >= 0)
            {
                string u = Cell(row, unitCol).ToLowerInvariant();
                if (u.StartsWith("lb")) unit = WeightUnit.Lb;
                else if (u.StartsWith("kg")) unit = WeightUnit.Kg;
            }

            double? setRpe = rpe >= 0 && TryNumber(Cell(row, rpe), out var x) && x is >= OneRepMax.MinRpe and <= OneRepMax.MaxRpe
                ? Math.Round(x * 2) / 2
                : null;

            entries.Add(new LogEntry
            {
                Date = day, Lift = lift, WeightKg = Math.Round(Units.ToKg(w, unit), 2), Reps = (int)r, Rpe = setRpe,
            });
        }

        return new ImportResult(entries, read, skipped, problems);
    }

    /// <summary>
    /// The Five3One app's export: a preamble (app version, export date, initial 1RMs), then one row per
    /// workout with the lift, training max, completed date and the main sets across the row as
    /// "Set N" (reps) / "Weight" column pairs. The last set of a 5/3/1 week is the AMRAP.
    /// </summary>
    private static ImportResult ImportFive3One(List<IReadOnlyList<string>> rows, ImportOptions options)
    {
        int start = rows.FindIndex(r => r.Count > 0 && r[0].Trim().Equals("Cycle#", StringComparison.OrdinalIgnoreCase));
        if (start < 0) throw new FormatException("This looks like a Five3One export, but it has no 'Cycle#' header row.");

        var header = rows[start].Select(h => h.Trim().ToLowerInvariant()).ToList();
        int lift = Find(header, ["lift"], "lift");
        int date = Find(header, ["completed date", "date"], "completed date");
        var setColumns = Enumerable.Range(0, header.Count - 1)
            .Where(i => header[i].StartsWith("set") && header[i + 1].StartsWith("weight"))
            .ToList();
        if (setColumns.Count == 0) throw new FormatException("Couldn't find any 'Set N' / 'Weight' columns.");

        // The preamble says the unit, e.g. "Initial 1RM(kg)" or "Initial 1RM(lb)".
        var unit = options.DefaultUnit;
        foreach (var cell in rows.Take(start).SelectMany(r => r).Select(c => c.ToLowerInvariant()))
        {
            if (cell.Contains("1rm(lb") || cell.Contains("1rm (lb")) unit = WeightUnit.Lb;
            else if (cell.Contains("1rm(kg") || cell.Contains("1rm (kg")) unit = WeightUnit.Kg;
        }

        var entries = new List<LogEntry>();
        var skipped = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        var problems = new List<string>();
        int read = 0;

        for (int i = start + 1; i < rows.Count; i++)
        {
            var row = rows[i];
            if (row.All(c => string.IsNullOrWhiteSpace(c))) continue;
            read++;
            string name = Cell(row, lift);
            if (MatchLift(name) is not { } l)
            {
                if (name.Length > 0) skipped[name] = skipped.GetValueOrDefault(name) + 1;
                continue;
            }
            if (!TryDate(Cell(row, date), options.DateFormat, out var day))
            {
                // Planned but not yet done workouts have no completed date.
                if (Cell(row, date).Length > 0) problems.Add($"Row {i + 1}: can't read date '{Cell(row, date)}'.");
                continue;
            }

            foreach (int c in setColumns)
            {
                if (!TryNumber(Cell(row, c), out var reps) || reps < 1 || reps != Math.Floor(reps)) continue;
                if (!TryNumber(Cell(row, c + 1), out var w) || w <= 0) continue;
                entries.Add(new LogEntry { Date = day, Lift = l, WeightKg = Math.Round(Units.ToKg(w, unit), 2), Reps = (int)reps });
            }
        }

        return new ImportResult(entries, read, skipped, problems);
    }

    /// <summary>Maps an exercise name to a competition lift. Variations (front squat, incline bench, RDL…) are not counted.</summary>
    public static Lift? MatchLift(string name)
    {
        string n = " " + new string(name.ToLowerInvariant().Select(c => char.IsLetterOrDigit(c) ? c : ' ').ToArray()) + " ";
        string[] variations = ["front", "box", "pause", "paused", "safety", "ssb", "goblet", "split", "hack", "zercher", "overhead", "split",
            "incline", "decline", "close", "dumbbell", " db ", "floor", "pin", "board", "romanian", " rdl ", "stiff", "deficit", "block", "rack",
            "trap", "hex", "single", "smith", "machine", "leg"];
        if (variations.Any(v => n.Contains(v.Length > 0 && v[0] == ' ' ? v : " " + v))) return null;

        if (n.Contains(" squat")) return Lift.Squat;
        if (n.Contains(" bench")) return Lift.Bench;
        if (n.Contains(" deadlift") || n.Contains(" dead lift") || n.Contains(" sumo ")) return Lift.Deadlift;
        return null;
    }

    private static string Cell(IReadOnlyList<string> row, int i) => i < row.Count ? row[i].Trim() : "";

    private static int Find(List<string> header, string[] names, string what)
    {
        int i = FindOptional(header, names);
        return i >= 0 ? i : throw new FormatException($"Couldn't find a {what} column. Headers: {string.Join(", ", header)}");
    }

    private static int FindOptional(List<string> header, string[] names)
    {
        foreach (var name in names)
        {
            int i = header.IndexOf(name);
            if (i >= 0) return i;
        }
        return -1;
    }

    private static bool TryNumber(string s, out double value) =>
        double.TryParse(s.Replace(" ", ""), NumberStyles.Float, CultureInfo.InvariantCulture, out value);

    private static bool TryDate(string s, string? format, out DateOnly date)
    {
        date = default;
        string[] formats = format is null ? DateFormats : [format];
        if (DateTime.TryParseExact(s, formats, CultureInfo.InvariantCulture, DateTimeStyles.AllowWhiteSpaces, out var dt)
            || (format is null && DateTime.TryParse(s, CultureInfo.GetCultureInfo("en-GB"), DateTimeStyles.AllowWhiteSpaces, out dt)))
        {
            date = DateOnly.FromDateTime(dt);
            return true;
        }
        return false;
    }
}
