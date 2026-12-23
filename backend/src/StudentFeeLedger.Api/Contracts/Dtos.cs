namespace StudentFeeLedger.Api.Contracts;

public record CreateBranchRequest(string Name);

public record BranchView(
    Guid Id,
    string Name,
    int Code,
    long NextReceiptSeq,
    string ReceiptNumberPrefix,
    DateTimeOffset CreatedAt);

public record CourseRequest(string Name, long Fee);

public record CreateProgramRequest(string Name, List<CourseRequest> Courses);

public record CourseView(
    Guid Id,
    Guid ProgramId,
    string ProgramName,
    string Name,
    long Fee,
    DateTimeOffset CreatedAt);

public record ProgramView(
    Guid Id,
    string Name,
    IReadOnlyList<CourseView> Courses,
    DateTimeOffset CreatedAt);

public record UpdateCourseFeeRequest(long Fee);
<<<<<<< HEAD
public record CreateCourseRequest(string Name, long Fee);
public record UpdateCourseRequest(string Name, long Fee);
public record UpdateProgramRequest(string Name);
=======
>>>>>>> origin/main

public record CreateStudentRequest(
    string Name,
    string Mobile,
    Guid BranchId,
    Guid ProgramId,
    List<Guid> CourseIds,
    decimal DiscountPercent);

public record StudentCourseView(
    Guid CourseId,
    string CourseName,
    long Fee,
    long Discount,
    long Payable);

public record StudentSummaryView(
    Guid Id,
    string Name,
    string Mobile,
    string ProgramName,
    Guid ProgramId,
    string BranchName,
    Guid BranchId,
    decimal DiscountPercent,
    long TotalFee,
    long TotalDiscount,
    long TotalPayable,
    long TotalPaid,
    long Due,
    DateTimeOffset EnrolledAt);

public record PaymentView(
    Guid Id,
    long ReceiptNumber,
    string ReceiptNumberText,
    Guid StudentId,
    string StudentName,
    Guid BranchId,
    string BranchName,
    long Amount,
    DateTimeOffset ReceivedAt,
    bool Reversed,
    Guid? ReversalId,
    string? ReversalReason,
    DateTimeOffset? ReversedAt);

public record StudentDetailsView(
    Guid Id,
    string Name,
    string Mobile,
    string ProgramName,
    Guid ProgramId,
    string BranchName,
    Guid BranchId,
    decimal DiscountPercent,
    long TotalFee,
    long TotalDiscount,
    long TotalPayable,
    long TotalPaid,
    long Due,
    DateTimeOffset EnrolledAt,
    IReadOnlyList<StudentCourseView> Courses,
    IReadOnlyList<PaymentView> Payments);

public record CreatePaymentRequest(
    long Amount,
    Guid BranchId,
    DateTimeOffset? ReceivedAt);

public record ReversalView(
    Guid Id,
    Guid PaymentId,
    long ReceiptNumber,
    string ReceiptNumberText,
    long Amount,
    string Reason,
    DateTimeOffset ReversedAt,
    Guid BranchId,
    string BranchName,
    string StudentName);

public record CreateReversalRequest(
    string Reason,
    DateTimeOffset? ReversedAt);

public record CollectionReportView(
    Guid BranchId,
    string BranchName,
    string Date,
    long GrossCollected,
    long ReversedAmount,
    long NetCollected,
    int PaymentCount,
    int ReversalCount,
    IReadOnlyList<PaymentView> Payments,
    IReadOnlyList<ReversalView> Reversals);

public record ProgramDueView(
    Guid ProgramId,
    string ProgramName,
    int StudentCount,
    long TotalPayable,
    long TotalPaid,
    long TotalDue);

public record DueReportView(
    Guid BranchId,
    string BranchName,
    int StudentCount,
    long TotalPayable,
    long TotalPaid,
    long TotalDue,
    IReadOnlyList<ProgramDueView> Programs);
