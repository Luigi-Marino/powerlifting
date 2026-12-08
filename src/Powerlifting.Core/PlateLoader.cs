namespace Powerlifting.Core;

/// <summary>A plate size and how many PAIRS of it are available.</summary>
public sealed record PlateStock(double Weight, int Pairs);

public sealed record PlateLoad(
    double Target,
    double Achieved,
    double BarWeight,
    double CollarsWeight,
    IReadOnlyList<double> PerSide)
{
    public bool IsExact => Math.Abs(Target - Achieved) < 1e-9;
    public double Difference => Target - Achieved;
}

/// <summary>Works out which plates go on each side of the bar for a target weight.</summary>
public static class PlateLoader
{
    public static IReadOnlyList<PlateStock> DefaultKg { get; } =
    [
        new(25, 8), new(20, 4), new(15, 2), new(10, 2), new(5, 2),
        new(2.5, 2), new(1.25, 2), new(0.5, 2), new(0.25, 2),
    ];

    public static IReadOnlyList<PlateStock> DefaultLb { get; } =
    [
        new(45, 8), new(35, 2), new(25, 2), new(10, 2), new(5, 2), new(2.5, 2),
    ];

    /// <summary>
    /// Loads the heaviest plates first, as on a competition platform. If the target can't be
    /// reached exactly, returns the heaviest load that does not exceed it.
    /// </summary>
    public static PlateLoad Load(double target, double barWeight, IEnumerable<PlateStock> stock, double collarsWeight = 0)
    {
        if (barWeight < 0) throw new ArgumentOutOfRangeException(nameof(barWeight));
        if (collarsWeight < 0) throw new ArgumentOutOfRangeException(nameof(collarsWeight));

        double empty = barWeight + collarsWeight;
        var perSide = new List<double>();
        // Work in thousandths to keep 0.25 kg / 1.25 kg sums exact.
        long remaining = ToMilli(Math.Max(0, (target - empty) / 2));

        foreach (var plate in stock.Where(p => p.Weight > 0 && p.Pairs > 0).OrderByDescending(p => p.Weight))
        {
            long size = ToMilli(plate.Weight);
            int used = 0;
            while (used < plate.Pairs && remaining >= size)
            {
                perSide.Add(plate.Weight);
                remaining -= size;
                used++;
            }
        }

        double achieved = target < empty ? empty : empty + 2 * perSide.Sum();
        return new PlateLoad(target, achieved, barWeight, collarsWeight, perSide);
    }

    private static long ToMilli(double value) => (long)Math.Round(value * 1000, MidpointRounding.AwayFromZero);
}
