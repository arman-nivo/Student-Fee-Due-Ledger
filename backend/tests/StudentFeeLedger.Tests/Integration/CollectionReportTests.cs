using System.Net;
using StudentFeeLedger.Tests.Infrastructure;

namespace StudentFeeLedger.Tests.Integration;

public class CollectionReportTests : IntegrationTestBase
{
    [Fact]
    public async Task A_payment_is_counted_on_its_bangladesh_day()
    {
        var branchId = await TestData.CreateBranchAsync(Api, "Dhaka day branch");
        var (programId, courseIds) = await TestData.CreateProgramAsync(Api, "Dhaka day batch", 5000);
        var studentId = await TestData.EnrollAsync(Api, branchId, programId, courseIds);

        // 18:30 UTC on 1 January is already 00:30 on 2 January in Dhaka.
        var payment = await Api.PostAsync<PaymentResponse>($"/students/{studentId}/payments", new
        {
            amount = 500,
            branchId,
            receivedAt = "2026-01-01T18:30:00Z"
        });

        Assert.Equal(HttpStatusCode.Created, payment.Status);

        var secondDay = await Api.GetAsync<CollectionReportResponse>(
            "/branches/" + branchId + "/collections?date=2026-01-02");
        var firstDay = await Api.GetAsync<CollectionReportResponse>(
            "/branches/" + branchId + "/collections?date=2026-01-01");

        Assert.Equal(500, secondDay.Body!.GrossCollected);
        Assert.Equal(1, secondDay.Body.PaymentCount);
        Assert.Equal(0, firstDay.Body!.GrossCollected);
    }

    [Fact]
    public async Task A_later_reversal_does_not_change_an_earlier_day()
    {
        var branchId = await TestData.CreateBranchAsync(Api, "Reversal day branch");
        var (programId, courseIds) = await TestData.CreateProgramAsync(Api, "Reversal day batch", 5000);
        var studentId = await TestData.EnrollAsync(Api, branchId, programId, courseIds);

        var payment = await Api.PostAsync<PaymentResponse>($"/students/{studentId}/payments", new
        {
            amount = 500,
            branchId,
            receivedAt = "2026-01-01T10:00:00Z"
        });

        var before = await Api.GetAsync<CollectionReportResponse>(
            "/branches/" + branchId + "/collections?date=2026-01-01");
        Assert.Equal(500, before.Body!.GrossCollected);
        Assert.Equal(0, before.Body.ReversedAmount);

        var reversal = await Api.PostAsync<ReversalResponse>($"/payments/{payment.Body!.Id}/reversal", new
        {
            reason = "ভুল হয়েছে",
            reversedAt = "2026-01-05T10:00:00Z"
        });
        Assert.Equal(HttpStatusCode.Created, reversal.Status);

        var after = await Api.GetAsync<CollectionReportResponse>(
            "/branches/" + branchId + "/collections?date=2026-01-01");
        Assert.Equal(500, after.Body!.GrossCollected);
        Assert.Equal(0, after.Body.ReversedAmount);
        Assert.Equal(500, after.Body.NetCollected);

        var reversalDay = await Api.GetAsync<CollectionReportResponse>(
            "/branches/" + branchId + "/collections?date=2026-01-05");
        Assert.Equal(0, reversalDay.Body!.GrossCollected);
        Assert.Equal(500, reversalDay.Body.ReversedAmount);
        Assert.Equal(-500, reversalDay.Body.NetCollected);
        Assert.Equal(1, reversalDay.Body.ReversalCount);
    }

    [Fact]
    public async Task The_collection_report_only_covers_the_selected_branch()
    {
        var branchA = await TestData.CreateBranchAsync(Api, "Branch A");
        var branchB = await TestData.CreateBranchAsync(Api, "Branch B");
        var (programId, courseIds) = await TestData.CreateProgramAsync(Api, "Two branch batch", 5000);
        var studentId = await TestData.EnrollAsync(Api, branchA, programId, courseIds);

        await Api.PostAsync<PaymentResponse>($"/students/{studentId}/payments",
            new { amount = 500, branchId = branchB });

        var reportA = await Api.GetAsync<CollectionReportResponse>(
            "/branches/" + branchA + "/collections");
        var reportB = await Api.GetAsync<CollectionReportResponse>(
            "/branches/" + branchB + "/collections");

        Assert.Equal(0, reportA.Body!.GrossCollected);
        Assert.Equal(500, reportB.Body!.GrossCollected);
    }
}

public record CollectionReportResponse(
    string BranchId,
    string BranchName,
    string Date,
    long GrossCollected,
    long ReversedAmount,
    long NetCollected,
    int PaymentCount,
    int ReversalCount);
