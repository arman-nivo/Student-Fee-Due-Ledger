using StudentFeeLedger.Api.Services;

namespace StudentFeeLedger.Tests.Unit;

public class MoneyCalculatorTests
{
    [Theory]
    [InlineData(87.5, 88)]
    [InlineData(187.5, 188)]
    [InlineData(0.5, 1)]
    [InlineData(0.4, 0)]
    [InlineData(99.49, 99)]
    public void RoundHalfUp_rounds_half_values_up(decimal value, long expected)
    {
        Assert.Equal(expected, MoneyCalculator.RoundHalfUp(value));
    }

    [Fact]
    public void CalculateDiscount_uses_the_documented_formula()
    {
        Assert.Equal(88, MoneyCalculator.CalculateDiscount(875, 10m));
        Assert.Equal(188, MoneyCalculator.CalculateDiscount(1875, 10m));
        Assert.Equal(0, MoneyCalculator.CalculateDiscount(1875, 0m));
        Assert.Equal(1875, MoneyCalculator.CalculateDiscount(1875, 100m));
    }

    [Fact]
    public void AllocateDiscount_rounds_the_total_not_every_course()
    {
        // Rounding every course on its own would give 88 + 88 = 176.
        // The rule says the total is 175, so the courses have to share it out.
        var parts = MoneyCalculator.AllocateDiscount(new long[] { 875, 875 }, 10m);

        Assert.Equal(175, parts.Sum());
        Assert.Equal(88, parts[0]);
        Assert.Equal(87, parts[1]);
        Assert.Equal(175, MoneyCalculator.CalculateDiscount(1750, 10m));
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(101)]
    [InlineData(10.555)]
    [InlineData(33.3333)]
    public void IsValidPercent_rejects_values_outside_the_allowed_range(decimal percent)
    {
        Assert.False(MoneyCalculator.IsValidPercent(percent));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(100)]
    [InlineData(15.5)]
    [InlineData(33.33)]
    public void IsValidPercent_accepts_values_inside_the_allowed_range(decimal percent)
    {
        Assert.True(MoneyCalculator.IsValidPercent(percent));
    }
}
