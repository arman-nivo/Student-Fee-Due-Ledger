namespace StudentFeeLedger.Api.Services;

/// <summary>
/// Receipt numbers are 10 digits: the 3 digit branch code followed by a 7 digit sequence that
/// is continuous per branch. Because the branch code is part of the number, a receipt always
/// tells which branch issued it, and the sequence never leaves a gap.
/// </summary>
public static class ReceiptNumber
{
    public const long MaxSequence = 9_999_999;

    public static long Build(int branchCode, long sequence)
    {
        if (branchCode is < 1 or > 999)
        {
            throw new InvalidOperationException("Branch code must be between 1 and 999.");
        }

        if (sequence is < 1 or > MaxSequence)
        {
            throw new InvalidOperationException("Receipt sequence exhausted for this branch.");
        }

        return branchCode * 10_000_000L + sequence;
    }

    public static string Format(long receiptNumber) => receiptNumber.ToString("D10");

    public static int BranchCodeOf(long receiptNumber) => (int)(receiptNumber / 10_000_000L);
}
