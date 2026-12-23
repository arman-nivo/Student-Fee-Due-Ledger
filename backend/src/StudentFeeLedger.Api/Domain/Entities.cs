using System.ComponentModel.DataAnnotations;

namespace StudentFeeLedger.Api.Domain;

/// <summary>A physical branch / counter location of the training institute.</summary>
public class Branch
{
    public Guid Id { get; set; }

    public string Name { get; set; } = string.Empty;

    /// <summary>
    /// Short numeric code (1..999). It is the leading part of every receipt number issued by
    /// this branch, so a receipt always tells which branch produced it.
    /// </summary>
    public int Code { get; set; }

    /// <summary>Last receipt sequence handed out by this branch. Guarded by a row lock.</summary>
    public long NextReceiptSeq { get; set; }

    public DateTimeOffset CreatedAt { get; set; }
}

/// <summary>
/// A batch / program, e.g. "Web Development - Spring 2027 Batch".
/// Named TrainingProgram in code because "Program" is taken by the top-level statements host.
/// </summary>
public class TrainingProgram
{
    public Guid Id { get; set; }

    public string Name { get; set; } = string.Empty;

    public DateTimeOffset CreatedAt { get; set; }

    public List<Course> Courses { get; set; } = new();
}

/// <summary>A single course inside a program, e.g. Frontend, Backend, Database.</summary>
public class Course
{
    public Guid Id { get; set; }

    public Guid ProgramId { get; set; }

    public TrainingProgram? Program { get; set; }

    public string Name { get; set; } = string.Empty;

    /// <summary>Current catalogue fee in whole Taka. Changing it never affects existing students.</summary>
    public long Fee { get; set; }

    public DateTimeOffset CreatedAt { get; set; }
}

/// <summary>A student enrolled at a branch into a program.</summary>
public class Student
{
    public Guid Id { get; set; }

    public string Name { get; set; } = string.Empty;

    public string Mobile { get; set; } = string.Empty;

    public Guid BranchId { get; set; }

    public Branch? Branch { get; set; }

    public Guid ProgramId { get; set; }

    public TrainingProgram? Program { get; set; }

    /// <summary>Discount percentage granted at admission time (0..100, max 2 decimals).</summary>
    public decimal DiscountPercent { get; set; }

    /// <summary>Sum of the course fee snapshots taken at admission time (whole Taka).</summary>
    public long TotalFee { get; set; }

    /// <summary>Total discount snapshot in whole Taka.</summary>
    public long TotalDiscount { get; set; }

    /// <summary>Total payable snapshot in whole Taka.</summary>
    public long TotalPayable { get; set; }

    public DateTimeOffset EnrolledAt { get; set; }

    public DateTimeOffset CreatedAt { get; set; }

    public List<StudentCourse> StudentCourses { get; set; } = new();

    public List<Payment> Payments { get; set; } = new();
}

/// <summary>
/// The fee of one course as it was at admission time. This snapshot is what keeps already
/// enrolled students immune to later catalogue fee changes.
/// </summary>
public class StudentCourse
{
    public Guid Id { get; set; }

    public Guid StudentId { get; set; }

    public Student? Student { get; set; }

    public Guid CourseId { get; set; }

    public Course? Course { get; set; }

    public string CourseName { get; set; } = string.Empty;

    /// <summary>Course fee snapshot in whole Taka.</summary>
    public long Fee { get; set; }

    /// <summary>Share of the total discount attributed to this course (whole Taka).</summary>
    public long Discount { get; set; }

    /// <summary>Fee minus discount (whole Taka).</summary>
    public long Payable { get; set; }
}

/// <summary>
/// An immutable money movement. A payment is never edited or deleted - a mistake is corrected
/// by creating a <see cref="PaymentReversal"/>.
/// </summary>
public class Payment
{
    public Guid Id { get; set; }

    public Guid StudentId { get; set; }

    public Student? Student { get; set; }

    /// <summary>Branch of the counter where the cash was actually received.</summary>
    public Guid BranchId { get; set; }

    public Branch? Branch { get; set; }

    /// <summary>10 digit receipt number: 3 digit branch code + 7 digit sequence.</summary>
    public long ReceiptNumber { get; set; }

    /// <summary>Amount received in whole Taka (always positive).</summary>
    public long Amount { get; set; }

    /// <summary>When the money was taken (UTC instant). May be back-dated, never in the future.</summary>
    public DateTimeOffset ReceivedAt { get; set; }

    /// <summary>Client supplied key that makes a retried request safe.</summary>
    public string? IdempotencyKey { get; set; }

    public DateTimeOffset CreatedAt { get; set; }

    public List<PaymentReversal> Reversals { get; set; } = new();
}

/// <summary>An audit record that cancels a <see cref="Payment"/>.</summary>
public class PaymentReversal
{
    public Guid Id { get; set; }

    /// <summary>Unique - a payment can be reversed at most once.</summary>
    public Guid PaymentId { get; set; }

    public Payment? Payment { get; set; }

    /// <summary>Always the branch of the original payment.</summary>
    public Guid BranchId { get; set; }

    public Branch? Branch { get; set; }

    /// <summary>Copy of the reversed amount.</summary>
    public long Amount { get; set; }

    /// <summary>Why the payment was reversed (mandatory).</summary>
    public string Reason { get; set; } = string.Empty;

    /// <summary>When the reversal was done (UTC instant).</summary>
    public DateTimeOffset ReversedAt { get; set; }

    /// <summary>Client supplied key that makes a retried request safe.</summary>
    public string? IdempotencyKey { get; set; }

    public DateTimeOffset CreatedAt { get; set; }
}
