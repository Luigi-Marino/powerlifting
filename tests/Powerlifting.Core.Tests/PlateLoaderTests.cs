using Powerlifting.Core;

namespace Powerlifting.Core.Tests;

public class PlateLoaderTests
{
    [Fact]
    public void LoadsHeaviestPlatesFirst()
    {
        var load = PlateLoader.Load(182.5, 20, PlateLoader.DefaultKg, collarsWeight: 5);
        Assert.True(load.IsExact);
        Assert.Equal([25, 25, 25, 2.5, 1.25], load.PerSide);
    }

    [Fact]
    public void SmallChangePlates_SumExactly()
    {
        var load = PlateLoader.Load(21, 20, PlateLoader.DefaultKg);
        Assert.True(load.IsExact);
        Assert.Equal([0.5], load.PerSide);
    }

    [Fact]
    public void Unreachable_ReturnsHeaviestLoadNotOverTarget()
    {
        var load = PlateLoader.Load(101, 20, PlateLoader.DefaultKg.Where(p => p.Weight >= 2.5));
        Assert.Equal(100, load.Achieved);
        Assert.Equal(1, load.Difference, 9);
    }

    [Fact]
    public void RespectsPlateInventory()
    {
        // Only one pair of 25s: the second 25 per side has to become a 20.
        var load = PlateLoader.Load(120, 20, [new PlateStock(25, 1), new PlateStock(20, 4)]);
        Assert.Equal([25, 20], load.PerSide);
        Assert.Equal(110, load.Achieved);
    }

    [Fact]
    public void TargetBelowBar_ReturnsEmptyBar()
    {
        var load = PlateLoader.Load(15, 20, PlateLoader.DefaultKg);
        Assert.Empty(load.PerSide);
        Assert.Equal(20, load.Achieved);
    }

    [Fact]
    public void Pounds_Work()
    {
        var load = PlateLoader.Load(315, 45, PlateLoader.DefaultLb);
        Assert.Equal([45, 45, 45], load.PerSide);
    }
}
