using Powerlifting.Core;

namespace Powerlifting.Core.Tests;

public class CsvTests
{
    [Fact]
    public void HandlesQuotesCommasAndNewlines()
    {
        var rows = Csv.Parse("a,b,c\n1,\"x, \"\"y\"\"\",\"multi\nline\"\r\n").ToList();
        Assert.Equal(2, rows.Count);
        Assert.Equal(["1", "x, \"y\"", "multi\nline"], rows[1]);
    }

    [Fact]
    public void LastLineWithoutNewline_IsRead() =>
        Assert.Equal(2, Csv.Parse("a,b\n1,2").Count());
}

public class LogImporterTests
{
    [Theory]
    [InlineData("Squat", Lift.Squat)]
    [InlineData("Back Squat (Barbell)", Lift.Squat)]
    [InlineData("Bench Press", Lift.Bench)]
    [InlineData("Deadlift", Lift.Deadlift)]
    [InlineData("Sumo Deadlift", Lift.Deadlift)]
    [InlineData("Front Squat", null)]
    [InlineData("Incline Bench Press", null)]
    [InlineData("Close Grip Bench", null)]
    [InlineData("Romanian Deadlift", null)]
    [InlineData("Overhead Press", null)]
    public void MatchLift_CountsOnlyCompetitionLifts(string name, Lift? expected) =>
        Assert.Equal(expected, LogImporter.MatchLift(name));

    [Fact]
    public void Import_ReadsSetsAndConvertsPounds()
    {
        const string csv = """
            Date,Exercise,Weight (lb),Reps,RPE
            2026-11-02,Squat,315,5,8
            2026-11-02,Front Squat,225,5,
            2026-11-03,Bench Press,225,3,
            """;
        var result = LogImporter.Import(new StringReader(csv));
        Assert.Equal(2, result.Entries.Count);
        Assert.Equal(142.88, result.Entries[0].WeightKg, 2);
        Assert.Equal(8, result.Entries[0].Rpe);
        Assert.Null(result.Entries[1].Rpe);
        Assert.Equal(1, result.SkippedExercises["Front Squat"]);
    }

    [Fact]
    public void Import_UnitColumnOverridesDefault()
    {
        const string csv = "date,exercise,weight,reps,unit\n09/12/2026,Deadlift,200,3,kg\n09/12/2026,Deadlift,405,1,lbs\n";
        var result = LogImporter.Import(new StringReader(csv), new ImportOptions { DefaultUnit = WeightUnit.Lb });
        Assert.Equal(200, result.Entries[0].WeightKg);
        Assert.Equal(183.7, result.Entries[1].WeightKg, 1);
        Assert.Equal(new DateOnly(2026, 12, 9), result.Entries[0].Date); // UK date order
    }

    [Fact]
    public void Import_MissingColumn_ExplainsWhich()
    {
        var ex = Assert.Throws<FormatException>(() => LogImporter.Import(new StringReader("date,exercise,reps\n")));
        Assert.Contains("weight", ex.Message);
    }

    [Fact]
    public void Import_BadDate_IsReportedNotFatal()
    {
        var result = LogImporter.Import(new StringReader("date,exercise,weight,reps\nyesterday,Squat,100,5\n2026-12-01,Squat,100,5\n"));
        Assert.Single(result.Entries);
        Assert.Single(result.Problems);
    }

    private const string Five3One = """
        "Five3One","87","Exported on","9 Dec 2026"
        " "," "," "
        "Initial 1RM(kg)","Deadlift","Squat","Bench Press","Military Press"
        "","172.79999","162.0","108.0","76.5"
        " "," "," "
        "Cycle#","Week","Lift","TM","Actual","Completed date","Notes","Rating","Set 1","Weight","Set 2","Weight","Set 3","Weight"
        "1","1","Bench Press","108.0","120.0","2026-12-09"," ","","5","70.0","5","80.0","9","92.5"
        "1","1","Military Press","76.5","80.0","2026-12-09"," ","","5","50.0","5","57.5","8","65.0"
        "1","1","Squat","162.0","","",""," ","","","","","",""

        """;

    [Fact]
    public void Five3One_ReadsEachSetAcrossTheRow()
    {
        var result = LogImporter.Import(new StringReader(Five3One));
        Assert.Equal(3, result.Entries.Count);
        Assert.All(result.Entries, e => Assert.Equal(Lift.Bench, e.Lift));
        Assert.Equal(new DateOnly(2026, 12, 9), result.Entries[0].Date);
        Assert.Equal((92.5, 9), (result.Entries[2].WeightKg, result.Entries[2].Reps));
        Assert.Equal(1, result.SkippedExercises["Military Press"]);
        Assert.Empty(result.Problems); // the unfinished squat row is skipped quietly
    }

    [Fact]
    public void Five3One_PoundExports_AreConverted()
    {
        var result = LogImporter.Import(new StringReader(Five3One.Replace("1RM(kg)", "1RM(lb)")));
        Assert.Equal(41.96, result.Entries[2].WeightKg, 2);
    }
}
