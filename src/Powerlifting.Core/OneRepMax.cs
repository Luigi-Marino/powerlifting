namespace Powerlifting.Core;

public enum OneRepMaxFormula { Rpe, Epley, Brzycki }

/// <summary>
/// Estimated one-rep max (e1RM) from a set of reps, optionally at an RPE.
/// The RPE model uses the widely used RTS-style chart: a set of R reps at RPE X
/// is treated as R + (10 - X) reps at RPE 10, i.e. reps plus reps-in-reserve.
/// </summary>
public static class OneRepMax
{
    public const double MinRpe = 6.0;
    public const double MaxRpe = 10.0;
    public const int MaxReps = 12;

    // Percentage of 1RM for N reps to failure (RPE 10), N = 1..16.
    private static readonly double[] PercentAtRpe10 =
    [
        100.0, 95.5, 92.2, 89.2, 86.3, 83.7, 81.1, 78.6,
        76.2, 73.9, 70.7, 68.0, 65.3, 62.6, 59.9, 57.4,
    ];

    /// <summary>Fraction of 1RM (0..1) that can be lifted for <paramref name="reps"/> at <paramref name="rpe"/>.</summary>
    public static double PercentOf1Rm(int reps, double rpe)
    {
        ValidateReps(reps);
        ValidateRpe(rpe);

        // Effective reps to failure; half RPE steps land between whole reps and are interpolated.
        double effective = reps + (MaxRpe - rpe);
        int lower = (int)Math.Floor(effective);
        double frac = effective - lower;
        double low = PercentAtRpe10[lower - 1];
        double high = lower < PercentAtRpe10.Length ? PercentAtRpe10[lower] : low;
        return (low + (high - low) * frac) / 100.0;
    }

    public static double Estimate(double weight, int reps, double rpe = MaxRpe, OneRepMaxFormula formula = OneRepMaxFormula.Rpe)
    {
        if (weight <= 0) throw new ArgumentOutOfRangeException(nameof(weight), "Weight must be positive.");
        ValidateReps(reps);
        ValidateRpe(rpe);

        return formula switch
        {
            OneRepMaxFormula.Rpe => weight / PercentOf1Rm(reps, rpe),
            // Classic formulas assume a set to failure, so reps in reserve are added to the rep count.
            OneRepMaxFormula.Epley => Epley(weight, reps + (MaxRpe - rpe)),
            OneRepMaxFormula.Brzycki => weight * 36.0 / (37.0 - (reps + (MaxRpe - rpe))),
            _ => throw new ArgumentOutOfRangeException(nameof(formula)),
        };
    }

    /// <summary>Weight to load for a target set, given a 1RM.</summary>
    public static double TargetWeight(double oneRepMax, int reps, double rpe) => oneRepMax * PercentOf1Rm(reps, rpe);

    private static double Epley(double weight, double reps) => reps <= 1 ? weight : weight * (1 + reps / 30.0);

    private static void ValidateReps(int reps)
    {
        if (reps is < 1 or > MaxReps)
            throw new ArgumentOutOfRangeException(nameof(reps), $"Reps must be between 1 and {MaxReps}.");
    }

    private static void ValidateRpe(double rpe)
    {
        if (rpe is < MinRpe or > MaxRpe || Math.Abs(rpe * 2 - Math.Round(rpe * 2)) > 1e-9)
            throw new ArgumentOutOfRangeException(nameof(rpe), "RPE must be 6 to 10 in steps of 0.5.");
    }
}
