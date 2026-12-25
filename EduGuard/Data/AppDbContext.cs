using EduGuard.Models;
using Microsoft.EntityFrameworkCore;

namespace EduGuard.Data;

public class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
    public DbSet<Account> Accounts => Set<Account>();
    public DbSet<StudentProfile> StudentProfiles => Set<StudentProfile>();
    public DbSet<AcademicResult> AcademicResults => Set<AcademicResult>();
    public DbSet<Consultation> Consultations => Set<Consultation>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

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
                table.HasCheckConstraint("CK_AcademicResults_Gpa", "[Gpa] IS NULL OR [Gpa] BETWEEN 0 AND 4");
                table.HasCheckConstraint("CK_AcademicResults_RegisteredCredits", "[RegisteredCredits] IS NULL OR [RegisteredCredits] >= 0");
                table.HasCheckConstraint("CK_AcademicResults_FailedCredits", "[FailedCredits] IS NULL OR [FailedCredits] >= 0");
                table.HasCheckConstraint("CK_AcademicResults_CreditCounts",
                    "[FailedCredits] IS NULL OR [RegisteredCredits] IS NULL OR [FailedCredits] <= [RegisteredCredits]");
            });

            entity.Property(result => result.Term).HasMaxLength(32);
            entity.Property(result => result.Gpa).HasPrecision(5, 4);
            entity.HasIndex(result => new { result.StudentId, result.Term }).IsUnique();
            entity.HasOne(result => result.Student)
                .WithMany()
                .HasForeignKey(result => result.StudentId)
                .OnDelete(DeleteBehavior.NoAction);
        });

        modelBuilder.Entity<Consultation>(entity =>
        {
            entity.ToTable("Consultations", table =>
                table.HasCheckConstraint("CK_Consultations_CreatedAtUtc", "DATEPART(TZOFFSET, [CreatedAtUtc]) = 0"));

            entity.Property(consultation => consultation.CreatedAtUtc)
                .HasDefaultValueSql("TODATETIMEOFFSET(SYSUTCDATETIME(), '+00:00')");
            entity.Property(consultation => consultation.Status).HasMaxLength(32);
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
