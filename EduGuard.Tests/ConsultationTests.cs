using System.ComponentModel.DataAnnotations;
using EduGuard.Data;
using EduGuard.Models;
using EduGuard.Services;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace EduGuard.Tests;

public sealed class ConsultationTests
{
    [Theory]
    [InlineData(ConsultationStatuses.Pending, true)]
    [InlineData(ConsultationStatuses.InProgress, true)]
    [InlineData(ConsultationStatuses.Completed, true)]
    [InlineData(null, false)]
    [InlineData("", false)]
    [InlineData("Ghi chú riêng", false)]
    public void AcceptsOnlySupportedStatuses(string? status, bool expected)
    {
        var input = new ConsultationStatusInput { Status = status };
        Assert.Equal(expected, Validator.TryValidateObject(input, new ValidationContext(input), null, true));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("  ")]
    public void RequiresAnInternalNote(string? note)
    {
        var input = new ConsultationCreateInput { Status = ConsultationStatuses.Pending, Note = note };
        Assert.False(Validator.TryValidateObject(input, new ValidationContext(input), null, true));
    }

    [Fact]
    public async Task PreservesAuthorNoteAndUtcWhenStatusChangesOrStudentIsReassigned()
    {
        await using var db = await OpenAsync();
        var service = new ConsultationService(db);
        var input = new ConsultationCreateInput { Note = "  Ghi chú riêng  ", Status = ConsultationStatuses.Pending };
        var ct = CancellationToken.None;
        Assert.False(await service.CreateAsync(2, 11, input, ct));
        var start = DateTimeOffset.UtcNow;
        Assert.True(await service.CreateAsync(1, 11, input, ct));
        var created = await db.Consultations.AsNoTracking().SingleAsync();
        Assert.Equal(1, created.AdvisorId);
        Assert.Equal(TimeSpan.Zero, created.CreatedAtUtc.Offset);
        Assert.InRange(created.CreatedAtUtc, start, DateTimeOffset.UtcNow);
        Assert.Equal("Ghi chú riêng", created.Note);

        Assert.Null(await service.GetHistoryAsync(2, 11, ct));
        Assert.False(await service.UpdateStatusAsync(2, created.Id, ConsultationStatuses.Completed, ct));
        Assert.True(await service.UpdateStatusAsync(1, created.Id, ConsultationStatuses.InProgress, ct));
        Assert.Equal([ConsultationStatuses.InProgress], (await service.GetStudentConsultationsAsync(3, ct)).Select(row => row.Status));
        Assert.Empty(await service.GetStudentConsultationsAsync(4, ct));

        await db.StudentProfiles.Where(s => s.Id == 11).ExecuteUpdateAsync(u => u.SetProperty(s => s.AdvisorId, 2));
        Assert.Null(await service.GetEditAsync(1, created.Id, ct));
        Assert.Null(await service.GetHistoryAsync(1, 11, ct));
        Assert.False(await service.UpdateStatusAsync(1, created.Id, ConsultationStatuses.Completed, ct));
        Assert.True(await service.UpdateStatusAsync(2, created.Id, ConsultationStatuses.Completed, ct));
        var entry = Assert.Single((await service.GetHistoryAsync(2, 11, ct))!.Entries);
        Assert.Equal("Cố vấn A", entry.Shared.AdvisorName);
        Assert.Equal(created.CreatedAtUtc, entry.CreatedAtUtc);
        Assert.Equal(created.Note, entry.Note);
        Assert.Equal(ConsultationStatuses.Completed, entry.Shared.Status);
    }

    [Fact]
    public async Task StudentSeesOnlySafeStatusesOfOwnProfileInNewestFirstOrder()
    {
        await using var db = await OpenAsync();
        const string legacy = "Trạng thái cũ chưa chuẩn hóa";
        var time = DateTimeOffset.UtcNow;
        db.Consultations.AddRange(
            new Consultation { StudentId = 11, AdvisorId = 1, CreatedAtUtc = time, Note = "Nội bộ A", Status = legacy },
            new Consultation { StudentId = 12, AdvisorId = 2, CreatedAtUtc = time, Note = "Nội bộ B", Status = ConsultationStatuses.InProgress },
            new Consultation { StudentId = 11, AdvisorId = 1, CreatedAtUtc = time.AddHours(-1), Note = "Nội bộ C", Status = ConsultationStatuses.Pending });
        await db.SaveChangesAsync();
        var service = new ConsultationService(db);
        Assert.Equal(["Chưa xác định", ConsultationStatuses.Pending], (await service.GetStudentConsultationsAsync(3, default)).Select(row => row.Status));
        Assert.Equal([ConsultationStatuses.InProgress], (await service.GetStudentConsultationsAsync(4, default)).Select(row => row.Status));
        Assert.Empty(await service.GetStudentConsultationsAsync(99, default));
        Assert.Equal(11, Assert.Single(await service.GetRosterAsync(1, default)).Id);
    }

    [Fact]
    public async Task StudentProjectionHasSharedFieldsButNoInternalNote()
    {
        await using var db = await OpenAsync();
        db.Consultations.Add(new Consultation { StudentId = 11, AdvisorId = 1, CreatedAtUtc = DateTimeOffset.UtcNow,
            Note = "INTERNAL_MARKER", Status = ConsultationStatuses.Completed, IsSimulation = true, SharedResponse = "SHARED_MARKER" });
        await db.SaveChangesAsync();

        var item = Assert.Single(await new ConsultationService(db).GetStudentConsultationsAsync(3, default));
        Assert.Equal("SHARED_MARKER", item.SharedResponse);
        Assert.True(item.IsSimulation);
        Assert.DoesNotContain("INTERNAL_MARKER", System.Text.Json.JsonSerializer.Serialize(item));
    }

    // SQLite stores UTC timestamps as text. The application uses SQL Server datetimeoffset.
    private sealed class TestDb(DbContextOptions<AppDbContext> options) : AppDbContext(options)
    {
        protected override void OnModelCreating(ModelBuilder builder)
        {
            base.OnModelCreating(builder);
            builder.Entity<Consultation>().Property(c => c.CreatedAtUtc).HasConversion<string>();
            builder.Entity<Consultation>().Property(c => c.ConsultedAtUtc).HasConversion<string>();
        }
    }

    private static async Task<AppDbContext> OpenAsync()
    {
        var db = new TestDb(new DbContextOptionsBuilder<AppDbContext>().UseSqlite("Data Source=:memory:").Options);
        await db.Database.OpenConnectionAsync();
        await db.Database.ExecuteSqlRawAsync("""
            CREATE TABLE Accounts (Id INTEGER PRIMARY KEY, DisplayName TEXT NOT NULL);
            CREATE TABLE StudentProfiles (Id INTEGER PRIMARY KEY, Code TEXT, FullName TEXT, AdvisorId INTEGER, AccountId INTEGER);
            CREATE TABLE Consultations (Id INTEGER PRIMARY KEY, StudentId INTEGER NOT NULL REFERENCES StudentProfiles(Id),
                AdvisorId INTEGER NOT NULL REFERENCES Accounts(Id), CreatedAtUtc TEXT NOT NULL, Note TEXT NOT NULL, Status TEXT NOT NULL,
                IsSimulation INTEGER NOT NULL DEFAULT 0, SimulationKey TEXT, Title TEXT, ConsultedAtUtc TEXT, StudentQuestion TEXT,
                SharedResponse TEXT, NextAction TEXT, FollowUpDate TEXT);
            INSERT INTO Accounts VALUES (1,'Cố vấn A'), (2,'Cố vấn B'), (3,'Sinh viên A'), (4,'Sinh viên B');
            INSERT INTO StudentProfiles VALUES (11,'TEST11','Sinh viên A',1,3), (12,'TEST12','Sinh viên B',2,4);
            """);
        return db;
    }
}
