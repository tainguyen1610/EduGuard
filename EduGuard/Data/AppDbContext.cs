using EduGuard.Models;
using Microsoft.EntityFrameworkCore;

namespace EduGuard.Data;

public class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
    public DbSet<CreditPolicy> CreditPolicies => Set<CreditPolicy>();
    public DbSet<Account> Accounts => Set<Account>();
    public DbSet<StudentProfile> StudentProfiles => Set<StudentProfile>();
    public DbSet<AcademicResult> AcademicResults => Set<AcademicResult>();
    public DbSet<ConfirmedAcademicTerm> ConfirmedAcademicTerms => Set<ConfirmedAcademicTerm>();
    public DbSet<Consultation> Consultations => Set<Consultation>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<CreditPolicy>(entity =>
        {
            entity.Property(p => p.Program).HasMaxLength(200);
            entity.Property(p => p.Source).HasMaxLength(400);
            entity.HasIndex(p => new { p.Program, p.Cohort }).IsUnique();
            entity.HasData(
                new CreditPolicy { Id = 1, Program = "Công nghệ thông tin", TotalCredits = 126, MainSemesters = 8, Source = "EduGuard · 126 tín chỉ do người dùng cung cấp" },
                new CreditPolicy { Id = 2, Program = "Quản trị kinh doanh", TotalCredits = 123, MainSemesters = 8 },
                new CreditPolicy { Id = 3, Program = "Công nghệ kỹ thuật ô tô", TotalCredits = 135, MainSemesters = 8 },
                new CreditPolicy { Id = 4, Program = "Logistics và Quản lý chuỗi cung ứng", TotalCredits = 125, MainSemesters = 8 },
                new CreditPolicy { Id = 5, Program = "Kế Toán", TotalCredits = 122, MainSemesters = 8 },
                new CreditPolicy { Id = 6, Program = "Quản trị khách sạn", TotalCredits = 124, MainSemesters = 8 },
                new CreditPolicy { Id = 7, Program = "Luật kinh tế", TotalCredits = 121, MainSemesters = 8 });
        });

        modelBuilder.Entity<Account>(entity =>
        {
            entity.ToTable("Accounts", table =>
                table.HasCheckConstraint("CK_Accounts_Role", "[Role] IN (N'Admin', N'Advisor', N'Student')"));

            entity.Property(account => account.UserName).HasMaxLength(128);
            entity.Property(account => account.PasswordHash).HasMaxLength(512);
            entity.Property(account => account.DisplayName).HasMaxLength(200);
            entity.Property(account => account.Role).HasConversion<string>().HasMaxLength(16);
            entity.HasIndex(account => account.UserName).IsUnique();
        });

        modelBuilder.Entity<StudentProfile>(entity =>
        {
            entity.Property(student => student.Code).HasMaxLength(32);
            entity.Property(student => student.FullName).HasMaxLength(200);
            entity.Property(student => student.Program).HasMaxLength(200);
            entity.HasIndex(student => student.Code).IsUnique();
            entity.HasIndex(student => student.AccountId).IsUnique().HasFilter("[AccountId] IS NOT NULL");

            entity.HasOne(student => student.Advisor)
                .WithMany()
                .HasForeignKey(student => student.AdvisorId)
                .OnDelete(DeleteBehavior.NoAction);
            entity.HasOne(student => student.Account)
                .WithOne()
                .HasForeignKey<StudentProfile>(student => student.AccountId)
                .OnDelete(DeleteBehavior.ClientNoAction);
        });

        modelBuilder.Entity<AcademicResult>(entity =>
        {
            entity.ToTable("AcademicResults", table =>
            {
                table.HasCheckConstraint("CK_AcademicResults_CumulativeGpa", "[CumulativeGpa] IS NULL OR [CumulativeGpa] BETWEEN 0 AND 4");
                table.HasCheckConstraint("CK_AcademicResults_Gpa", "[Gpa] IS NULL OR [Gpa] BETWEEN 0 AND 4");
                table.HasCheckConstraint("CK_AcademicResults_RegisteredCredits", "[RegisteredCredits] IS NULL OR [RegisteredCredits] >= 0");
                table.HasCheckConstraint("CK_AcademicResults_FailedCredits", "[FailedCredits] IS NULL OR [FailedCredits] >= 0");
                table.HasCheckConstraint("CK_AcademicResults_CreditCounts",
                    "[FailedCredits] IS NULL OR [RegisteredCredits] IS NULL OR [FailedCredits] <= [RegisteredCredits]");
            });

            entity.Property(result => result.Term).HasMaxLength(32);
            entity.Property(result => result.Gpa).HasPrecision(5, 4);
            entity.Property(result => result.CumulativeGpa).HasPrecision(5, 4);
            entity.Property(result => result.CreditExceptionReason).HasMaxLength(400);
            entity.HasOne<Account>().WithMany().HasForeignKey(r => r.CreditConfirmedById).OnDelete(DeleteBehavior.NoAction);
            entity.HasIndex(result => new { result.StudentId, result.Term }).IsUnique();
            entity.HasOne(result => result.Student)
                .WithMany()
                .HasForeignKey(result => result.StudentId)
                .OnDelete(DeleteBehavior.NoAction);
        });

        modelBuilder.Entity<ConfirmedAcademicTerm>(entity =>
        {
            entity.HasKey(term => term.Term);
            entity.Property(term => term.Term).HasMaxLength(32);
        });

        modelBuilder.Entity<Consultation>(entity =>
        {
            entity.ToTable("Consultations", table =>
                table.HasCheckConstraint("CK_Consultations_CreatedAtUtc", "DATEPART(TZOFFSET, [CreatedAtUtc]) = 0"));

            entity.Property(consultation => consultation.CreatedAtUtc)
                .HasDefaultValueSql("TODATETIMEOFFSET(SYSUTCDATETIME(), '+00:00')");
            entity.Property(consultation => consultation.Status).HasMaxLength(32);
            entity.Property(c => c.SimulationKey).HasMaxLength(100);
            entity.Property(c => c.Title).HasMaxLength(200);
            entity.Property(c => c.StudentQuestion).HasMaxLength(2000);
            entity.Property(c => c.SharedResponse).HasMaxLength(2000);
            entity.Property(c => c.NextAction).HasMaxLength(2000);
            entity.HasIndex(c => c.SimulationKey).IsUnique().HasFilter("[SimulationKey] IS NOT NULL")
                .HasDatabaseName("UX_Consultations_SimulationKey");
            entity.HasOne(consultation => consultation.Student)
                .WithMany()
                .HasForeignKey(consultation => consultation.StudentId)
                .OnDelete(DeleteBehavior.NoAction);
            entity.HasOne(consultation => consultation.Advisor)
                .WithMany()
                .HasForeignKey(consultation => consultation.AdvisorId)
                .OnDelete(DeleteBehavior.NoAction);
        });
    }
}
