using StudentFeeLedger.Api.Services;

namespace StudentFeeLedger.Tests.Unit;

public class ReceiptNumberTests
{
    [Fact]
    public void Receipt_numbers_are_ten_digits()
    {
        var receipt = ReceiptNumber.Build(1, 1);
        Assert.Equal(10, ReceiptNumber.Format(receipt).Length);
        Assert.Equal("0010000001", ReceiptNumber.Format(receipt));
    }

    [Fact]
    public void Receipt_numbers_start_with_the_branch_code()
    {
        Assert.Equal("0010000001", ReceiptNumber.Format(ReceiptNumber.Build(1, 1)));
        Assert.Equal("0020000042", ReceiptNumber.Format(ReceiptNumber.Build(2, 42)));
        Assert.Equal("0420000007", ReceiptNumber.Format(ReceiptNumber.Build(42, 7)));
    }

    [Fact]
    public void Branch_code_can_be_read_back_from_a_receipt()
    {
        var receipt = ReceiptNumber.Build(17, 512);
        Assert.Equal(17, ReceiptNumber.BranchCodeOf(receipt));
    }

    [Fact]
    public void Sequence_numbers_are_continuous()
    {
        Assert.Equal(ReceiptNumber.Build(3, 10) + 1, ReceiptNumber.Build(3, 11));
    }

    [Fact]
    public void An_exhausted_sequence_is_rejected()
    {
        Assert.Throws<InvalidOperationException>(() =>
            ReceiptNumber.Build(1, ReceiptNumber.MaxSequence + 1));
    }
}
