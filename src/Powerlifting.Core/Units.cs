namespace Powerlifting.Core;

public enum WeightUnit { Kg, Lb }

public enum Sex { Male, Female }

public enum Lift { Squat, Bench, Deadlift }

/// <summary>Weight conversion. Everything is stored in kilograms; pounds are a display concern.</summary>
public static class Units
{
    public const double KgPerLb = 0.45359237;

    public static double ToKg(double value, WeightUnit unit) => unit == WeightUnit.Kg ? value : value * KgPerLb;

    public static double FromKg(double kg, WeightUnit unit) => unit == WeightUnit.Kg ? kg : kg / KgPerLb;

    public static string Label(WeightUnit unit) => unit == WeightUnit.Kg ? "kg" : "lb";

    /// <summary>Rounds to the nearest multiple of <paramref name="step"/> (e.g. 2.5 kg or 5 lb).</summary>
    public static double RoundTo(double value, double step) =>
        step <= 0 ? value : Math.Round(value / step, MidpointRounding.AwayFromZero) * step;
}
