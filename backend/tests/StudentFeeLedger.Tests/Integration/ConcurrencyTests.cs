using System.Net;
using StudentFeeLedger.Tests.Infrastructure;

namespace StudentFeeLedger.Tests.Integration;

/// <summary>
/// Several cashiers work on the same student and on the same counter at the same time.
/// These tests prove that the database, not the process, keeps the books correct.
/// </summary>
public class ConcurrencyTests : IntegrationTestBase
{
    [Fact]
    public async Task Parallel_cashiers_cannot_take_more_than_the_due()
    {
        var branchId = await TestData.CreateBranchAsync(Api, "Busy branch");
        var (programId, courseIds) = await TestData.CreateProgramAsync(Api, "Busy batch", 1000);
        var studentId = await TestData.EnrollAsync(Api, branchId, programId, courseIds);

        var tasks = Enumerable.Range(0, 10).Select(index =>
            Api.PostAsync<PaymentResponse>($"/students/{studentId}/payments",
                new { amount = 150, branchId }, "key-" + index));

        var responses = await Task.WhenAll(tasks);

        var accepted = responses.Count(response => response.Status == HttpStatusCode.Created);
        var rejected = responses.Count(response => (int)response.Status == 422);

        Assert.Equal(10, accepted + rejected);
        Assert.True(accepted <= 6, "at most 6 payments of 150 fit into a due of 1000");
        Assert.True(rejected >= 4, "the rest must be rejected with 422");

        var student = await Api.GetAsync<StudentResponse>("/students/" + studentId);
        Assert.True(student.Body!.TotalPaid <= 1000, "the collected money can never exceed the due");
        Assert.Equal(1000 - student.Body.TotalPaid, student.Body.Due);
        Assert.Equal(accepted * 150, student.Body.TotalPaid);
    }

    [Fact]
    public async Task Parallel_payments_at_one_counter_get_continuous_receipt_numbers()
    {
        var branchId = await TestData.CreateBranchAsync(Api, "Counter branch");
        var (programId, courseIds) = await TestData.CreateProgramAsync(Api, "Counter batch", 5000);

        var studentIds = new List<string>();
        for (var index = 0; index < 12; index++)
        {
            studentIds.Add(await TestData.EnrollAsync(Api, branchId, programId, courseIds, 0m,
                "Student " + index, "0170000" + index.ToString("D4")));
        }

        var tasks = studentIds.Select((studentId, index) =>
            Api.PostAsync<PaymentResponse>($"/students/{studentId}/payments",
                new { amount = 100, branchId }, "counter-" + index));

        var responses = await Task.WhenAll(tasks);
        Assert.All(responses, response => Assert.Equal(HttpStatusCode.Created, response.Status));

        var receipts = responses.Select(response => response.Body!.ReceiptNumberText).ToList();
        Assert.Equal(receipts.Count, receipts.Distinct().Count());

        // The last seven digits are the per branch sequence: it must not skip a number.
        var sequences = receipts
            .Select(receipt => long.Parse(receipt.Substring(3)))
            .OrderBy(value => value)
            .ToList();

        for (var index = 0; index < sequences.Count; index++)
        {
            Assert.Equal(index + 1, sequences[index]);
        }
    }

    [Fact]
    public async Task The_same_payment_can_only_be_reversed_once_under_concurrency()
    {
        var branchId = await TestData.CreateBranchAsync(Api, "Reverse race branch");
        var (programId, courseIds) = await TestData.CreateProgramAsync(Api, "Reverse race batch", 1000);
        var studentId = await TestData.EnrollAsync(Api, branchId, programId, courseIds);

        var payment = await Api.PostAsync<PaymentResponse>($"/students/{studentId}/payments",
            new { amount = 500, branchId });

        var tasks = Enumerable.Range(0, 5).Select(index =>
            Api.PostAsync<ReversalResponse>($"/payments/{payment.Body!.Id}/reversal",
                new { reason = "attempt " + index }, "reverse-" + index));

        var responses = await Task.WhenAll(tasks);

        Assert.Equal(1, responses.Count(response => response.Status == HttpStatusCode.Created));
        Assert.All(
            responses.Where(response => response.Status != HttpStatusCode.Created),
            response => Assert.Equal(HttpStatusCode.Conflict, response.Status));
    }

    [Fact]
    public async Task Parallel_requests_with_one_idempotency_key_book_the_money_once()
    {
        var branchId = await TestData.CreateBranchAsync(Api, "Double click branch");
        var (programId, courseIds) = await TestData.CreateProgramAsync(Api, "Double click batch", 1000);
        var studentId = await TestData.EnrollAsync(Api, branchId, programId, courseIds);

        var tasks = Enumerable.Range(0, 5).Select(_ =>
            Api.PostAsync<PaymentResponse>($"/students/{studentId}/payments",
                new { amount = 300, branchId }, "double-click"));

        var responses = await Task.WhenAll(tasks);

        var receipts = responses
            .Where(response => response.Status == HttpStatusCode.Created)
            .Select(response => response.Body!.ReceiptNumberText)
            .Distinct()
            .ToList();

        // Every request carried the same key, so exactly one payment can have been booked.
        Assert.Single(receipts);

        var student = await Api.GetAsync<StudentResponse>("/students/" + studentId);
        Assert.Equal(300, student.Body!.TotalPaid);
        Assert.Equal(700, student.Body.Due);
    }
}
