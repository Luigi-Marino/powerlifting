namespace Powerlifting.Core;

public enum Equipment { Raw, SinglePly }

public enum Event { FullPower, BenchOnly }

/// <summary>Bodyweight-adjusted scores used to compare lifters of different sizes. All inputs in kilograms.</summary>
public static class Scores
{
    /// <summary>DOTS (2019). Bodyweight is clamped to the formula's range.</summary>
    public static double Dots(double totalKg, double bodyweightKg, Sex sex)
    {
        Guard(totalKg, bodyweightKg);
        var (a, b, c, d, e, min, max) = sex == Sex.Male
            ? (-0.0000010930, 0.0007391293, -0.1918759221, 24.0900756, -307.75076, 40.0, 210.0)
            : (-0.0000010706, 0.0005158568, -0.1126655495, 13.6175032, -57.96288, 40.0, 150.0);
        double x = Math.Clamp(bodyweightKg, min, max);
        double denominator = a * Math.Pow(x, 4) + b * Math.Pow(x, 3) + c * x * x + d * x + e;
        return totalKg * 500.0 / denominator;
    }

    /// <summary>Wilks coefficient (original formula). Multiply by a total to get the Wilks score.</summary>
    public static double WilksCoefficient(double bodyweightKg, Sex sex)
    {
        if (bodyweightKg <= 0) throw new ArgumentOutOfRangeException(nameof(bodyweightKg));
        var (a, b, c, d, e, f, min, max) = sex == Sex.Male
            ? (-216.0475144, 16.2606339, -0.002388645, -0.00113732, 7.01863e-06, -1.291e-08, 40.0, 201.9)
            : (594.31747775582, -27.23842536447, 0.82112226871, -0.00930733913, 4.731582e-05, -9.054e-08, 26.51, 154.53);
        double x = Math.Clamp(bodyweightKg, min, max);
        double denominator = a + b * x + c * x * x + d * Math.Pow(x, 3) + e * Math.Pow(x, 4) + f * Math.Pow(x, 5);
        return 500.0 / denominator;
    }

    public static double Wilks(double totalKg, double bodyweightKg, Sex sex)
    {
        Guard(totalKg, bodyweightKg);
        return totalKg * WilksCoefficient(bodyweightKg, sex);
    }

    /// <summary>IPF GL points (2020 coefficients).</summary>
    public static double IpfGl(double totalKg, double bodyweightKg, Sex sex,
        Equipment equipment = Equipment.Raw, Event lifts = Event.FullPower)
    {
        Guard(totalKg, bodyweightKg);
        if (bodyweightKg < 35) return 0; // The IPF does not score lifters under 35 kg.

        var (a, b, c) = (sex, equipment, lifts) switch
        {
            (Sex.Male, Equipment.Raw, Event.FullPower) => (1199.72839, 1025.18162, 0.00921),
            (Sex.Male, Equipment.SinglePly, Event.FullPower) => (1236.25115, 1449.21864, 0.01644),
            (Sex.Male, Equipment.Raw, Event.BenchOnly) => (320.98041, 281.40258, 0.01008),
            (Sex.Male, Equipment.SinglePly, Event.BenchOnly) => (381.22073, 733.79378, 0.02398),
            (Sex.Female, Equipment.Raw, Event.FullPower) => (610.32796, 1045.59282, 0.03048),
            (Sex.Female, Equipment.SinglePly, Event.FullPower) => (758.63878, 949.31382, 0.02435),
            (Sex.Female, Equipment.Raw, Event.BenchOnly) => (142.40398, 442.52671, 0.04724),
            (Sex.Female, Equipment.SinglePly, Event.BenchOnly) => (221.82209, 357.00377, 0.02937),
            _ => throw new ArgumentOutOfRangeException(nameof(equipment)),
        };
        return totalKg * 100.0 / (a - b * Math.Exp(-c * bodyweightKg));
    }

    private static void Guard(double totalKg, double bodyweightKg)
    {
        if (totalKg < 0) throw new ArgumentOutOfRangeException(nameof(totalKg), "Total cannot be negative.");
        if (bodyweightKg <= 0) throw new ArgumentOutOfRangeException(nameof(bodyweightKg), "Bodyweight must be positive.");
    }
}
