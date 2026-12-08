using Powerlifting.Core;

namespace Powerlifting.Web.Components;

public static class LiftStyle
{
    /// <summary>Each lift keeps one colour everywhere, matching the slabs on luigi-marino.com.</summary>
    public static string Color(Lift lift) => lift switch
    {
        Lift.Squat => "var(--c1)",
        Lift.Bench => "var(--c2)",
        _ => "var(--c3)",
    };

    public static string Name(Lift lift) => lift switch
    {
        Lift.Squat => "Squat",
        Lift.Bench => "Bench",
        _ => "Deadlift",
    };
}
