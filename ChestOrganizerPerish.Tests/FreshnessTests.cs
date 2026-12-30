using System.Linq;
using Xunit;

namespace ChestOrganizerPerish.Tests;

public class FreshnessTests {
    // Default calendar: 24 hours per day, 108 days per year.
    private static Freshness Fresh(double hours) => Freshness.Create(0.0, hours, 24.0, 108.0);
    private static Freshness Spoiling(double level) => Freshness.Create(level, 0.0, 24.0, 108.0);

    [Fact]
    public void SpoilingFirst_MostSpoiledFirst_ThenByTimeLeft() {
        var expected = new[] { Spoiling(0.9), Spoiling(0.1), Fresh(0.2), Fresh(5), Fresh(30), Fresh(24 * 100), Fresh(24 * 200) };
        Assert.Equal(expected, expected.Reverse().Order());
    }

    [Theory]
    [InlineData(5.01, 5.04)]
    [InlineData(240.0, 240.9)]
    [InlineData(24 * 216.0, 24 * 218.0)]
    public void DifferencesTooSmallForTooltip_CountAsEqual(double x, double y) {
        Assert.Equal(0, Fresh(x).CompareTo(Fresh(y)));
    }

    [Theory]
    [InlineData(5.0, 5.2)]
    [InlineData(23.9, 24.1)]
    [InlineData(240.0, 244.0)]
    [InlineData(24 * 107.0, 24 * 109.0)]
    public void VisibleDifferences_AreOrdered(double less, double more) {
        Assert.True(Fresh(less).CompareTo(Fresh(more)) < 0);
    }
}
