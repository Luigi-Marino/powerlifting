// Turns a workout-app CSV export into the public summary the website shows.
// The CSV never leaves your machine: only performance.json is written into the site.
//
//   dotnet run --project tools/Powerlifting.Import -- export.csv --bodyweight 93
using System.Globalization;
using System.Text.Json;
using Powerlifting.Core;

if (args.Length == 0 || args.Contains("--help") || args.Contains("-h"))
{
    Console.WriteLine("""
        Usage: dotnet run --project tools/Powerlifting.Import -- <export.csv> [options]

          --bodyweight <n>     Bodyweight, in the weight unit below. Adds DOTS, IPF GL and Wilks.
          --sex <male|female>  Used for the scores. Default: male.
          --unit <kg|lb>       Unit of the CSV's weights if its header doesn't say. Default: kg.
          --date-format <f>    Exact date format if detection fails, e.g. dd/MM/yyyy.
          --out <path>         Where to write. Default: src/Powerlifting.Web/wwwroot/data/performance.json
          --max-reps <n>       Ignore sets above n reps for e1RM (AMRAPs overestimate). Default: 10.
          --dry-run            Show what would be published without writing anything.
        """);
    return args.Length == 0 ? 1 : 0;
}

string csvPath = args[0];
string? Opt(string name) => Array.IndexOf(args, name) is var i and >= 0 && i + 1 < args.Length ? args[i + 1] : null;

var unit = Opt("--unit")?.ToLowerInvariant().StartsWith("lb") == true ? WeightUnit.Lb : WeightUnit.Kg;
var sex = Opt("--sex")?.ToLowerInvariant().StartsWith('f') == true ? Sex.Female : Sex.Male;
double? bodyweight = Opt("--bodyweight") is { } bw
    ? Units.ToKg(double.Parse(bw, CultureInfo.InvariantCulture), unit)
    : null;
string output = Opt("--out") ?? Path.Combine(FindRepoRoot(), "src", "Powerlifting.Web", "wwwroot", "data", "performance.json");

if (!File.Exists(csvPath))
{
    Console.Error.WriteLine($"File not found: {csvPath}");
    return 1;
}

ImportResult result;
try
{
    using var reader = new StreamReader(csvPath);
    result = LogImporter.Import(reader, new ImportOptions { DefaultUnit = unit, DateFormat = Opt("--date-format") });
}
catch (FormatException ex)
{
    Console.Error.WriteLine(ex.Message);
    return 1;
}

Console.WriteLine($"Read {result.RowsRead} rows: {result.Entries.Count} sets of squat, bench and deadlift.");
foreach (var lift in Enum.GetValues<Lift>())
    Console.WriteLine($"  {lift,-9} {result.Entries.Count(e => e.Lift == lift)} sets");
if (result.SkippedExercises.Count > 0)
    Console.WriteLine("Not counted (accessories and variations): " +
        string.Join(", ", result.SkippedExercises.OrderByDescending(s => s.Value).Select(s => $"{s.Key} ({s.Value})")));
foreach (var problem in result.Problems.Take(10)) Console.WriteLine("  ! " + problem);
if (result.Problems.Count > 10) Console.WriteLine($"  ! …and {result.Problems.Count - 10} more");

if (result.Entries.Count == 0)
{
    Console.Error.WriteLine("No competition lifts found, so nothing was written.");
    return 1;
}

int maxReps = Opt("--max-reps") is { } mr ? int.Parse(mr, CultureInfo.InvariantCulture) : Performance.DefaultMaxRepsForE1rm;
var summary = Performance.Summarise(result.Entries, sex, bodyweight, maxReps);
Console.WriteLine();
foreach (var l in summary.Lifts)
    Console.WriteLine($"{l.Lift,-9} e1RM {l.BestEstimatedMaxKg,6:0.0} kg  (from {l.BestSet.WeightKg:0.##} x {l.BestSet.Reps} on {l.BestSet.Date:yyyy-MM-dd})");
if (summary.EstimatedTotalKg is { } total) Console.WriteLine($"Total     {total,6:0.0} kg");
if (summary.Scores is { } s) Console.WriteLine($"DOTS {s.Dots:0.0}  IPF GL {s.IpfGl:0.0}  Wilks {s.Wilks:0.0}");

if (args.Contains("--dry-run"))
{
    Console.WriteLine("\nDry run: nothing written.");
    return 0;
}

Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(output))!);
File.WriteAllText(output, JsonSerializer.Serialize(summary, PerformanceJson.Options) + Environment.NewLine);
Console.WriteLine($"\nWrote {output}");
Console.WriteLine("Commit and push that file to publish. Your CSV isn't needed in the repo.");
return 0;

static string FindRepoRoot()
{
    for (var dir = new DirectoryInfo(Directory.GetCurrentDirectory()); dir is not null; dir = dir.Parent)
        if (dir.GetFiles("Powerlifting.slnx").Length > 0) return dir.FullName;
    return Directory.GetCurrentDirectory();
}
