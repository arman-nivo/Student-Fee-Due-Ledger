namespace StudentFeeLedger.Api.Services;

/// <summary>
/// All money in this system is whole Taka (integer). Discount percentages may have up to
/// two decimal places and are rounded half away from zero (87.5 -&gt; 88), as required by the brief.
/// </summary>
public static class MoneyCalculator
{
    public static long RoundHalfUp(decimal value) =>
        (long)Math.Round(value, 0, MidpointRounding.AwayFromZero);

    /// <summary>Total discount = total fee x percent / 100, rounded to whole Taka, half up.</summary>
    public static long CalculateDiscount(long totalFee, decimal discountPercent) =>
        RoundHalfUp(totalFee * discountPercent / 100m);

    /// <summary>
    /// Splits the total discount over the individual courses so that the parts add up exactly to
    /// the total discount (largest remainder method). The brief only fixes the total, so this is
    /// our documented decision - see DECISIONS.md.
    /// </summary>
    public static IReadOnlyList<long> AllocateDiscount(IReadOnlyList<long> fees, decimal discountPercent)
    {
        var result = new List<long>(fees.Count);
        if (fees.Count == 0) return result;

        var remainders = new List<(int Index, decimal Remainder)>(fees.Count);
        long floorSum = 0;

        foreach (var fee in fees)
        {
            var exact = fee * discountPercent / 100m;
            var floor = (long)Math.Floor(exact);
            floorSum += floor;
            result.Add(floor);
            remainders.Add((result.Count - 1, exact - floor));
        }

        var total = CalculateDiscount(fees.Sum(), discountPercent);
        var toDistribute = total - floorSum;

        if (toDistribute > 0)
        {
            var order = remainders
                .OrderByDescending(r => r.Remainder)
                .ThenBy(r => r.Index)
                .ToList();

            for (var i = 0; i < toDistribute; i++)
            {
                result[order[i % order.Count].Index] += 1;
            }
        }

        return result;
    }

    public static bool IsValidPercent(decimal percent) =>
        percent >= 0m && percent <= 100m && decimal.Round(percent, 2) == percent;
}
