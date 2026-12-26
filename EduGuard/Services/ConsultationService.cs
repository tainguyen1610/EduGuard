using System.Data;
using EduGuard.Data;
using EduGuard.Models;
using Microsoft.EntityFrameworkCore;

namespace EduGuard.Services;

public sealed class ConsultationService(AppDbContext db)
{
    private IQueryable<StudentProfile> AssignedStudents(int advisorId) =>
        db.StudentProfiles.AsNoTracking().Where(s => s.AdvisorId == advisorId);

    private static IQueryable<ConsultationStudent> StudentLabels(IQueryable<StudentProfile> students) =>
        students.Select(s => new ConsultationStudent(s.Id, s.Code, s.FullName));

    private IQueryable<Consultation> AssignedConsultations(int advisorId) =>
        db.Consultations.Where(c => c.Student.AdvisorId == advisorId);

    public Task<List<ConsultationStudent>> GetRosterAsync(int advisorId, CancellationToken ct) =>
        StudentLabels(AssignedStudents(advisorId).OrderBy(s => s.Code)).ToListAsync(ct);

    public Task<ConsultationStudent?> GetAssignedStudentAsync(int advisorId, int studentId, CancellationToken ct) =>
        StudentLabels(AssignedStudents(advisorId).Where(s => s.Id == studentId)).SingleOrDefaultAsync(ct);

    public async Task<ConsultationHistoryViewModel?> GetHistoryAsync(int advisorId, int studentId, CancellationToken ct)
    {
        var student = await GetAssignedStudentAsync(advisorId, studentId, ct);
        if (student is null) return null;

        var entries = await AssignedConsultations(advisorId).AsNoTracking().Where(c => c.StudentId == studentId)
            .OrderByDescending(c => c.ConsultedAtUtc ?? c.CreatedAtUtc).ThenByDescending(c => c.Id)
            .Select(c => new ConsultationHistoryEntry(c.Id, c.CreatedAtUtc, c.Note,
                new SharedConsultation(c.ConsultedAtUtc, c.Advisor.DisplayName, ConsultationStatuses.Display(c.Status),
                    c.Title, c.StudentQuestion, c.SharedResponse, c.NextAction, c.FollowUpDate, c.IsSimulation))).ToListAsync(ct);
        return new(student, entries);
    }

    public async Task<IReadOnlyList<SharedConsultation>> GetStudentConsultationsAsync(int accountId, CancellationToken ct)
    {
        return await db.Consultations.AsNoTracking().Where(c => c.Student.AccountId == accountId)
            .OrderByDescending(c => c.CreatedAtUtc).ThenByDescending(c => c.Id)
            .Select(c => new SharedConsultation(c.ConsultedAtUtc, c.IsSimulation ? c.Advisor.DisplayName : "",
                ConsultationStatuses.Display(c.Status), c.Title, c.StudentQuestion, c.SharedResponse, c.NextAction,
                c.FollowUpDate, c.IsSimulation)).ToListAsync(ct);
    }

    public async Task<bool> CreateAsync(int advisorId, int studentId, ConsultationCreateInput input, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(input.Note) || input.Status is not string status || !ConsultationStatuses.All.Contains(status))
            throw new ArgumentException("Nội dung hoặc trạng thái tư vấn không hợp lệ.", nameof(input));

        // Keep the assignment stable until SQL Server has inserted the consultation.
        await using var transaction = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, ct);
        if (!await AssignedStudents(advisorId).AnyAsync(s => s.Id == studentId, ct))
            return false;

        db.Consultations.Add(new Consultation
        {
            StudentId = studentId,
            AdvisorId = advisorId,
            CreatedAtUtc = DateTimeOffset.UtcNow,
            Note = input.Note.Trim(),
            Status = status
        });
        await db.SaveChangesAsync(ct);
        await transaction.CommitAsync(ct);
        return true;
    }

    public Task<ConsultationEditViewModel?> GetEditAsync(int advisorId, int id, CancellationToken ct) =>
        AssignedConsultations(advisorId).AsNoTracking().Where(c => c.Id == id)
            .Select(c => new ConsultationEditViewModel(c.Id, c.StudentId, c.Student.FullName,
                new ConsultationStatusInput { Status = c.Status })).SingleOrDefaultAsync(ct);

    public async Task<bool> UpdateStatusAsync(int advisorId, int id, string status, CancellationToken ct)
    {
        if (!ConsultationStatuses.All.Contains(status))
            throw new ArgumentException("Trạng thái tư vấn không hợp lệ.", nameof(status));

        var changed = await AssignedConsultations(advisorId).Where(c => c.Id == id)
            .ExecuteUpdateAsync(update => update.SetProperty(c => c.Status, status), ct);
        return changed == 1;
    }
}
