using System.Net;
using StudentFeeLedger.Tests.Infrastructure;

namespace StudentFeeLedger.Tests.Integration;

public class PaymentTests : IntegrationTestBase
{
    [Fact]
    public async Task A_payment_gets_a_ten_digit_receipt_with_the_branch_code()
    {
        var branchId = await TestData.CreateBranchAsync(Api, "Payment branch");
        var (programId, courseIds) = await TestData.CreateProgramAsync(Api, "Payment batch", 1000);
        var studentId = await TestData.EnrollAsync(Api, branchId, programId, courseIds);

        var response = await Api.PostAsync<PaymentResponse>($"/students/{studentId}/payments", new
        {
            amount = 500,
            branchId
        });

        Assert.Equal(HttpStatusCode.Created, response.Status);
        var payment = response.Body!;
        Assert.Equal(10, payment.ReceiptNumberText.Length);
        Assert.StartsWith("001", payment.ReceiptNumberText);
        Assert.Equal(500, payment.Amount);
    }

    [Fact]
    public async Task More_than_the_due_is_rejected_with_422()
    {
        var branchId = await TestData.CreateBranchAsync(Api, "Overpay branch");
        var (programId, courseIds) = await TestData.CreateProgramAsync(Api, "Overpay batch", 1000);
        var studentId = await TestData.EnrollAsync(Api, branchId, programId, courseIds);

        var response = await Api.PostAsync<PaymentResponse>($"/students/{studentId}/payments", new
        {
            amount = 1001,
            branchId
        });

        Assert.Equal((HttpStatusCode)422, response.Status);
        Assert.Contains("AMOUNT_EXCEEDS_DUE", response.Raw);

        var student = await Api.GetAsync<StudentResponse>("/students/" + studentId);
        Assert.Equal(0, student.Body!.TotalPaid);
        Assert.Equal(1000, student.Body.Due);
    }

    [Fact]
    public async Task Zero_and_negative_amounts_are_rejected()
    {
        var branchId = await TestData.CreateBranchAsync(Api, "Invalid amount branch");
        var (programId, courseIds) = await TestData.CreateProgramAsync(Api, "Invalid amount batch", 1000);
        var studentId = await TestData.EnrollAsync(Api, branchId, programId, courseIds);

        var zero = await Api.PostAsync<PaymentResponse>($"/students/{studentId}/payments", new { amount = 0, branchId });
        Assert.Equal(HttpStatusCode.BadRequest, zero.Status);

        var negative = await Api.PostAsync<PaymentResponse>($"/students/{studentId}/payments", new { amount = -50, branchId });
        Assert.Equal(HttpStatusCode.BadRequest, negative.Status);
    }

    [Fact]
    public async Task The_same_idempotency_key_books_the_money_only_once()
    {
        var branchId = await TestData.CreateBranchAsync(Api, "Idempotent branch");
        var (programId, courseIds) = await TestData.CreateProgramAsync(Api, "Idempotent batch", 1000);
        var studentId = await TestData.EnrollAsync(Api, branchId, programId, courseIds);

        var first = await Api.PostAsync<PaymentResponse>($"/students/{studentId}/payments",
            new { amount = 500, branchId }, "same-key");

        var second = await Api.PostAsync<PaymentResponse>($"/students/{studentId}/payments",
            new { amount = 500, branchId }, "same-key");

        Assert.Equal(HttpStatusCode.Created, first.Status);
        Assert.Equal(first.Body!.ReceiptNumberText, second.Body!.ReceiptNumberText);

        var student = await Api.GetAsync<StudentResponse>("/students/" + studentId);
        Assert.Equal(500, student.Body!.TotalPaid);
    }

    [Fact]
    public async Task A_future_payment_date_is_rejected()
    {
        var branchId = await TestData.CreateBranchAsync(Api, "Future branch");
        var (programId, courseIds) = await TestData.CreateProgramAsync(Api, "Future batch", 1000);
        var studentId = await TestData.EnrollAsync(Api, branchId, programId, courseIds);

        var response = await Api.PostAsync<PaymentResponse>($"/students/{studentId}/payments", new
        {
            amount = 100,
            branchId,
            receivedAt = DateTimeOffset.UtcNow.AddDays(2).ToString("o")
        });

        Assert.Equal((HttpStatusCode)422, response.Status);
        Assert.Contains("FUTURE_DATE", response.Raw);
    }

    [Fact]
    public async Task A_payment_can_be_reversed_only_once_and_needs_a_reason()
    {
        var branchId = await TestData.CreateBranchAsync(Api, "Reversal branch");
        var (programId, courseIds) = await TestData.CreateProgramAsync(Api, "Reversal batch", 1000);
        var studentId = await TestData.EnrollAsync(Api, branchId, programId, courseIds);

        var payment = await Api.PostAsync<PaymentResponse>($"/students/{studentId}/payments",
            new { amount = 500, branchId });
        var paymentId = payment.Body!.Id;

        var withoutReason = await Api.PostAsync<ReversalResponse>($"/payments/{paymentId}/reversal",
            new { reason = "   " });
        Assert.Equal(HttpStatusCode.BadRequest, withoutReason.Status);

        var reversal = await Api.PostAsync<ReversalResponse>($"/payments/{paymentId}/reversal",
            new { reason = "ভুল করে টাকা নেওয়া হয়েছে" });
        Assert.Equal(HttpStatusCode.Created, reversal.Status);
        Assert.Equal(500, reversal.Body!.Amount);

        var second = await Api.PostAsync<ReversalResponse>($"/payments/{paymentId}/reversal",
            new { reason = "আবার" });
        Assert.Equal(HttpStatusCode.Conflict, second.Status);

        var student = await Api.GetAsync<StudentResponse>("/students/" + studentId);
        Assert.Equal(0, student.Body!.TotalPaid);
        Assert.Equal(1000, student.Body.Due);
    }

    [Fact]
    public async Task A_reversed_payment_keeps_its_receipt_number()
    {
        var branchId = await TestData.CreateBranchAsync(Api, "Receipt branch");
        var (programId, courseIds) = await TestData.CreateProgramAsync(Api, "Receipt batch", 1000);
        var studentId = await TestData.EnrollAsync(Api, branchId, programId, courseIds);

        var payment = await Api.PostAsync<PaymentResponse>($"/students/{studentId}/payments",
            new { amount = 500, branchId });
        var receipt = payment.Body!.ReceiptNumberText;

        await Api.PostAsync<ReversalResponse>($"/payments/{payment.Body.Id}/reversal",
            new { reason = "ভুল হয়েছে" });

        var next = await Api.PostAsync<PaymentResponse>($"/students/{studentId}/payments",
            new { amount = 100, branchId });

        Assert.NotEqual(receipt, next.Body!.ReceiptNumberText);
    }
}

public record PaymentResponse(
    string Id,
    long ReceiptNumber,
    string ReceiptNumberText,
    string StudentId,
    string StudentName,
    string BranchId,
    string BranchName,
    long Amount,
    DateTimeOffset ReceivedAt,
    bool Reversed,
    string? ReversalId,
    string? ReversalReason,
    DateTimeOffset? ReversedAt);

public record ReversalResponse(
    string Id,
    string PaymentId,
    long ReceiptNumber,
    string ReceiptNumberText,
    long Amount,
    string Reason,
    DateTimeOffset ReversedAt,
    string BranchId,
    string BranchName,
    string StudentName);
