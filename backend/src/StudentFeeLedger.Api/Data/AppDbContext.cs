using System.Text;
using Microsoft.EntityFrameworkCore;
using StudentFeeLedger.Api.Domain;

namespace StudentFeeLedger.Api.Data;

public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options)
    {
    }

    public DbSet<Branch> Branches => Set<Branch>();
    public DbSet<TrainingProgram> Programs => Set<TrainingProgram>();
    public DbSet<Course> Courses => Set<Course>();
    public DbSet<Student> Students => Set<Student>();
    public DbSet<StudentCourse> StudentCourses => Set<StudentCourse>();
    public DbSet<Payment> Payments => Set<Payment>();
    public DbSet<PaymentReversal> Reversals => Set<PaymentReversal>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<Branch>(e =>
        {
            e.ToTable("branches");
            e.HasKey(x => x.Id);
            e.Property(x => x.Name).HasMaxLength(120).IsRequired();
            e.Property(x => x.CreatedAt).HasColumnType("timestamptz");
            e.Property(x => x.NextReceiptSeq).HasDefaultValue(0L);
            e.HasIndex(x => x.Name).IsUnique().HasDatabaseName("uq_branches_name");
            e.HasIndex(x => x.Code).IsUnique().HasDatabaseName("uq_branches_code");
        });

        modelBuilder.Entity<TrainingProgram>(e =>
        {
            e.ToTable("programs");
            e.HasKey(x => x.Id);
            e.Property(x => x.Name).HasMaxLength(160).IsRequired();
            e.Property(x => x.CreatedAt).HasColumnType("timestamptz");
            e.HasIndex(x => x.Name).IsUnique().HasDatabaseName("uq_programs_name");
        });

        modelBuilder.Entity<Course>(e =>
        {
            e.ToTable("courses");
            e.HasKey(x => x.Id);
            e.Property(x => x.Name).HasMaxLength(120).IsRequired();
            e.Property(x => x.CreatedAt).HasColumnType("timestamptz");
            e.HasOne(x => x.Program).WithMany(p => p.Courses)
                .HasForeignKey(x => x.ProgramId).OnDelete(DeleteBehavior.Cascade);
            e.HasIndex(x => new { x.ProgramId, x.Name }).IsUnique().HasDatabaseName("uq_courses_program_name");
        });

        modelBuilder.Entity<Student>(e =>
        {
            e.ToTable("students");
            e.HasKey(x => x.Id);
            e.Property(x => x.Name).HasMaxLength(120).IsRequired();
            e.Property(x => x.Mobile).HasMaxLength(20).IsRequired();
            e.Property(x => x.DiscountPercent).HasColumnType("numeric(5,2)");
            e.Property(x => x.EnrolledAt).HasColumnType("timestamptz");
            e.Property(x => x.CreatedAt).HasColumnType("timestamptz");
            e.HasOne(x => x.Branch).WithMany().HasForeignKey(x => x.BranchId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.Program).WithMany().HasForeignKey(x => x.ProgramId).OnDelete(DeleteBehavior.Restrict);
            e.HasIndex(x => x.Name).HasDatabaseName("ix_students_name");
            e.HasIndex(x => x.Mobile).HasDatabaseName("ix_students_mobile");
        });

        modelBuilder.Entity<StudentCourse>(e =>
        {
            e.ToTable("student_courses");
            e.HasKey(x => x.Id);
            e.Property(x => x.CourseName).HasMaxLength(120).IsRequired();
            e.HasOne(x => x.Student).WithMany(s => s.StudentCourses)
                .HasForeignKey(x => x.StudentId).OnDelete(DeleteBehavior.Cascade);
            e.HasOne(x => x.Course).WithMany()
                .HasForeignKey(x => x.CourseId).OnDelete(DeleteBehavior.Restrict);
            e.HasIndex(x => new { x.StudentId, x.CourseId }).IsUnique().HasDatabaseName("uq_student_courses_student_course");
        });

        modelBuilder.Entity<Payment>(e =>
        {
            e.ToTable("payments");
            e.HasKey(x => x.Id);
            e.Property(x => x.ReceivedAt).HasColumnType("timestamptz");
            e.Property(x => x.CreatedAt).HasColumnType("timestamptz");
            e.Property(x => x.IdempotencyKey).HasMaxLength(100);
            e.HasOne(x => x.Student).WithMany(s => s.Payments)
                .HasForeignKey(x => x.StudentId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.Branch).WithMany().HasForeignKey(x => x.BranchId).OnDelete(DeleteBehavior.Restrict);
            e.HasIndex(x => new { x.BranchId, x.ReceiptNumber }).IsUnique().HasDatabaseName("uq_payments_branch_receipt");
            e.HasIndex(x => x.StudentId).HasDatabaseName("ix_payments_student");
            e.HasIndex(x => new { x.BranchId, x.ReceivedAt }).HasDatabaseName("ix_payments_branch_received_at");
            e.HasIndex(x => new { x.StudentId, x.IdempotencyKey })
                .IsUnique()
                .HasFilter("idempotency_key IS NOT NULL")
                .HasDatabaseName("uq_payments_student_idempotency_key");
        });

        modelBuilder.Entity<PaymentReversal>(e =>
        {
            e.ToTable("payment_reversals");
            e.HasKey(x => x.Id);
            e.Property(x => x.Reason).HasMaxLength(500).IsRequired();
            e.Property(x => x.ReversedAt).HasColumnType("timestamptz");
            e.Property(x => x.CreatedAt).HasColumnType("timestamptz");
            e.Property(x => x.IdempotencyKey).HasMaxLength(100);
            e.HasOne(x => x.Payment).WithMany(p => p.Reversals)
                .HasForeignKey(x => x.PaymentId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.Branch).WithMany().HasForeignKey(x => x.BranchId).OnDelete(DeleteBehavior.Restrict);
            e.HasIndex(x => x.PaymentId).IsUnique().HasDatabaseName("uq_payment_reversals_payment");
            e.HasIndex(x => new { x.BranchId, x.ReversedAt }).HasDatabaseName("ix_payment_reversals_branch_reversed_at");
            e.HasIndex(x => x.IdempotencyKey).HasDatabaseName("ix_payment_reversals_idempotency_key");
        });

        ApplySnakeCaseNames(modelBuilder);
    }

    protected override void ConfigureConventions(ModelConfigurationBuilder configurationBuilder)
    {
        configurationBuilder.Properties<decimal>().HavePrecision(12, 2);
    }

    /// <summary>Applies a snake_case convention to every column so the schema stays predictable.</summary>
    private static void ApplySnakeCaseNames(ModelBuilder modelBuilder)
    {
        foreach (var entityType in modelBuilder.Model.GetEntityTypes())
        {
            foreach (var property in entityType.GetProperties())
            {
                property.SetColumnName(Naming.ToSnakeCase(property.Name));
            }
        }
    }
}

public static class Naming
{
    public static string ToSnakeCase(string name)
    {
        var sb = new StringBuilder();
        for (var i = 0; i < name.Length; i++)
        {
            var c = name[i];
            if (char.IsUpper(c))
            {
                if (i > 0 && (!char.IsUpper(name[i - 1]) || (i + 1 < name.Length && !char.IsUpper(name[i + 1]))))
                {
                    sb.Append('_');
                }
                sb.Append(char.ToLowerInvariant(c));
            }
            else
            {
                sb.Append(c);
            }
        }
        return sb.ToString();
    }
}
