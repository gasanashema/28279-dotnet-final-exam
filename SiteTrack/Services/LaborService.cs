using Microsoft.EntityFrameworkCore;
using SiteTrack.Data;
using SiteTrack.Models;

namespace SiteTrack.Services;

public record AttendanceInput(
    int ProjectId,
    int WorkerId,
    DateTime WorkDate,
    string AttendanceStatus,
    string? WorkDescription);

public record BulkAttendanceEntryInput(
    int WorkerId,
    string AttendanceStatus,
    string? WorkDescription);

public record BulkAttendanceInput(
    int ProjectId,
    DateTime WorkDate,
    IReadOnlyList<BulkAttendanceEntryInput> Entries);

public record PaymentCreateInput(
    int AttendanceId,
    decimal? AmountPaid,
    string PaymentStatus,
    string? Notes);

public record PaymentUpdateInput(
    decimal AmountPaid,
    string PaymentStatus,
    string? Notes);

public record LaborOperationResult(
    bool Success,
    string? ErrorMessage = null,
    int? EntityId = null,
    int AffectedCount = 0);

public interface ILaborService
{
    Task<LaborOperationResult> RecordAttendanceAsync(
        AttendanceInput input,
        int actorUserId,
        CancellationToken cancellationToken = default);

    Task<LaborOperationResult> UpdateAttendanceAsync(
        int attendanceId,
        AttendanceInput input,
        int actorUserId,
        CancellationToken cancellationToken = default);

    Task<LaborOperationResult> DeleteAttendanceAsync(
        int attendanceId,
        int actorUserId,
        CancellationToken cancellationToken = default);

    Task<LaborOperationResult> BulkMarkAttendanceAsync(
        BulkAttendanceInput input,
        int actorUserId,
        CancellationToken cancellationToken = default);

    Task<LaborOperationResult> RecordPaymentAsync(
        PaymentCreateInput input,
        int actorUserId,
        CancellationToken cancellationToken = default);

    Task<LaborOperationResult> UpdatePaymentAsync(
        int paymentId,
        PaymentUpdateInput input,
        int actorUserId,
        CancellationToken cancellationToken = default);

    Task<LaborOperationResult> MarkPaymentPaidAsync(
        int paymentId,
        int actorUserId,
        CancellationToken cancellationToken = default);

    Task<LaborOperationResult> BatchSettlePaymentsAsync(
        IReadOnlyList<int> paymentIds,
        int actorUserId,
        IReadOnlyList<int>? scopedProjectIds = null,
        CancellationToken cancellationToken = default);

    Task<LaborOperationResult> DeletePaymentAsync(
        int paymentId,
        int actorUserId,
        CancellationToken cancellationToken = default);
}

/// <summary>
/// Manages construction workforce attendance and daily wage payments with strict 1:1 PRESENT guards.
/// </summary>
public class LaborService : ILaborService
{
    public static readonly string[] AllowedAttendanceStatuses = ["Present", "Absent", "Half-Day"];
    public static readonly string[] AllowedPaymentStatuses = ["Pending", "Paid"];

    private readonly SiteTrackDbContext _context;
    private readonly IAuditService _auditService;

    public LaborService(SiteTrackDbContext context, IAuditService auditService)
    {
        _context = context;
        _auditService = auditService;
    }

    public async Task<LaborOperationResult> RecordAttendanceAsync(
        AttendanceInput input,
        int actorUserId,
        CancellationToken cancellationToken = default)
    {
        if (!AllowedAttendanceStatuses.Contains(input.AttendanceStatus))
        {
            return new LaborOperationResult(false, "Select a valid attendance status (Present, Absent, or Half-Day).");
        }

        var worker = await _context.SiteWorkers
            .AsNoTracking()
            .FirstOrDefaultAsync(w => w.Id == input.WorkerId, cancellationToken);
        if (worker == null)
        {
            return new LaborOperationResult(false, "Selected site worker does not exist.");
        }

        if (!string.Equals(worker.Status, "Active", StringComparison.OrdinalIgnoreCase))
        {
            return new LaborOperationResult(
                false,
                $"Worker '{worker.FullName}' is {worker.Status}. Only Active workers can be marked for attendance.");
        }

        var normalizedDate = input.WorkDate.Date;
        var existing = await _context.WorkerAttendances
            .IgnoreQueryFilters()
            .FirstOrDefaultAsync(
                a => a.ProjectId == input.ProjectId && a.WorkerId == input.WorkerId && a.WorkDate == normalizedDate,
                cancellationToken);

        if (existing != null && !existing.IsDeleted)
        {
            return new LaborOperationResult(
                false,
                $"Attendance has already been recorded for '{worker.FullName}' on this project for {normalizedDate:yyyy-MM-dd}.");
        }

        var description = string.IsNullOrWhiteSpace(input.WorkDescription) ? null : input.WorkDescription.Trim();
        WorkerAttendance record;

        if (existing != null)
        {
            existing.IsDeleted = false;
            existing.DeletedAt = null;
            existing.DeletedById = null;
            existing.AttendanceStatus = input.AttendanceStatus;
            existing.WorkDescription = description;
            existing.RecordedById = actorUserId;
            record = existing;
        }
        else
        {
            record = new WorkerAttendance
            {
                ProjectId = input.ProjectId,
                WorkerId = input.WorkerId,
                WorkDate = normalizedDate,
                AttendanceStatus = input.AttendanceStatus,
                WorkDescription = description,
                RecordedById = actorUserId
            };
            _context.WorkerAttendances.Add(record);
        }

        await _context.SaveChangesAsync(cancellationToken);

        await _auditService.RecordAsync(
            actorUserId,
            "Create",
            "WorkerAttendance",
            record.Id,
            $"Marked {worker.FullName} as '{record.AttendanceStatus}' on project #{input.ProjectId} ({normalizedDate:yyyy-MM-dd}).",
            cancellationToken);

        return new LaborOperationResult(true, EntityId: record.Id, AffectedCount: 1);
    }

    public async Task<LaborOperationResult> UpdateAttendanceAsync(
        int attendanceId,
        AttendanceInput input,
        int actorUserId,
        CancellationToken cancellationToken = default)
    {
        if (!AllowedAttendanceStatuses.Contains(input.AttendanceStatus))
        {
            return new LaborOperationResult(false, "Select a valid attendance status (Present, Absent, or Half-Day).");
        }

        var existing = await _context.WorkerAttendances
            .FirstOrDefaultAsync(a => a.Id == attendanceId, cancellationToken);
        if (existing == null)
        {
            return new LaborOperationResult(false, "Attendance record not found.");
        }

        var worker = await _context.SiteWorkers
            .AsNoTracking()
            .FirstOrDefaultAsync(w => w.Id == input.WorkerId, cancellationToken);
        if (worker == null || !string.Equals(worker.Status, "Active", StringComparison.OrdinalIgnoreCase))
        {
            return new LaborOperationResult(false, "Only Active workers can be assigned to an attendance record.");
        }

        var normalizedDate = input.WorkDate.Date;
        var hasPayment = await _context.WorkerPayments
            .AnyAsync(p => p.AttendanceId == attendanceId, cancellationToken);
        if (hasPayment && !string.Equals(input.AttendanceStatus, "Present", StringComparison.OrdinalIgnoreCase))
        {
            return new LaborOperationResult(
                false,
                "Cannot change attendance status away from Present while a linked wage payment exists.");
        }

        var conflict = await _context.WorkerAttendances
            .AnyAsync(
                a => a.Id != attendanceId &&
                     a.ProjectId == input.ProjectId &&
                     a.WorkerId == input.WorkerId &&
                     a.WorkDate == normalizedDate,
                cancellationToken);
        if (conflict)
        {
            return new LaborOperationResult(
                false,
                $"Another attendance entry already exists for '{worker.FullName}' on this project for {normalizedDate:yyyy-MM-dd}.");
        }

        existing.ProjectId = input.ProjectId;
        existing.WorkerId = input.WorkerId;
        existing.WorkDate = normalizedDate;
        existing.AttendanceStatus = input.AttendanceStatus;
        existing.WorkDescription = string.IsNullOrWhiteSpace(input.WorkDescription) ? null : input.WorkDescription.Trim();

        await _context.SaveChangesAsync(cancellationToken);

        await _auditService.RecordAsync(
            actorUserId,
            "Update",
            "WorkerAttendance",
            existing.Id,
            $"Updated attendance #{existing.Id} for '{worker.FullName}' ({existing.AttendanceStatus}, {normalizedDate:yyyy-MM-dd}).",
            cancellationToken);

        return new LaborOperationResult(true, EntityId: existing.Id, AffectedCount: 1);
    }

    public async Task<LaborOperationResult> DeleteAttendanceAsync(
        int attendanceId,
        int actorUserId,
        CancellationToken cancellationToken = default)
    {
        var existing = await _context.WorkerAttendances
            .Include(a => a.Worker)
            .FirstOrDefaultAsync(a => a.Id == attendanceId, cancellationToken);
        if (existing == null)
        {
            return new LaborOperationResult(false, "Attendance record not found.");
        }

        var hasPayment = await _context.WorkerPayments
            .AnyAsync(p => p.AttendanceId == attendanceId, cancellationToken);
        if (hasPayment)
        {
            return new LaborOperationResult(
                false,
                "Cannot delete an attendance record that is already linked to a worker payment.");
        }

        _context.SoftDelete(existing, actorUserId);
        await _context.SaveChangesAsync(cancellationToken);

        await _auditService.RecordAsync(
            actorUserId,
            "Delete",
            "WorkerAttendance",
            existing.Id,
            $"Soft-deleted attendance #{existing.Id} for '{existing.Worker?.FullName ?? $"Worker #{existing.WorkerId}"}'.",
            cancellationToken);

        return new LaborOperationResult(true, EntityId: existing.Id, AffectedCount: 1);
    }

    public async Task<LaborOperationResult> BulkMarkAttendanceAsync(
        BulkAttendanceInput input,
        int actorUserId,
        CancellationToken cancellationToken = default)
    {
        if (input.Entries.Count == 0)
        {
            return new LaborOperationResult(false, "Select at least one active worker to mark attendance.");
        }

        var normalizedDate = input.WorkDate.Date;
        var requestedWorkerIds = input.Entries.Select(e => e.WorkerId).Distinct().ToList();
        if (requestedWorkerIds.Count != input.Entries.Count)
        {
            return new LaborOperationResult(false, "Duplicate worker rows detected in bulk submission.");
        }

        var workersById = await _context.SiteWorkers
            .AsNoTracking()
            .Where(w => requestedWorkerIds.Contains(w.Id))
            .ToDictionaryAsync(w => w.Id, cancellationToken);

        foreach (var entry in input.Entries)
        {
            if (!AllowedAttendanceStatuses.Contains(entry.AttendanceStatus))
            {
                return new LaborOperationResult(false, $"Invalid attendance status '{entry.AttendanceStatus}'.");
            }

            if (!workersById.TryGetValue(entry.WorkerId, out var worker) ||
                !string.Equals(worker.Status, "Active", StringComparison.OrdinalIgnoreCase))
            {
                var name = workersById.TryGetValue(entry.WorkerId, out var found) ? found.FullName : $"#{entry.WorkerId}";
                return new LaborOperationResult(
                    false,
                    $"Worker '{name}' is not Active and cannot be marked for attendance.");
            }
        }

        var existingForDay = await _context.WorkerAttendances
            .IgnoreQueryFilters()
            .Where(a => a.ProjectId == input.ProjectId && a.WorkDate == normalizedDate && requestedWorkerIds.Contains(a.WorkerId))
            .ToDictionaryAsync(a => a.WorkerId, cancellationToken);

        var activeDuplicate = existingForDay.Values.FirstOrDefault(a => !a.IsDeleted);
        if (activeDuplicate != null)
        {
            var dupName = workersById[activeDuplicate.WorkerId].FullName;
            return new LaborOperationResult(
                false,
                $"Attendance already exists for '{dupName}' on {normalizedDate:yyyy-MM-dd}. Uncheck pre-recorded workers before submitting.");
        }

        Microsoft.EntityFrameworkCore.Storage.IDbContextTransaction? tx = null;
        if (_context.Database.IsRelational())
        {
            tx = await _context.Database.BeginTransactionAsync(cancellationToken);
        }

        try
        {
            foreach (var entry in input.Entries)
            {
                var desc = string.IsNullOrWhiteSpace(entry.WorkDescription) ? null : entry.WorkDescription.Trim();
                if (existingForDay.TryGetValue(entry.WorkerId, out var deletedRow))
                {
                    deletedRow.IsDeleted = false;
                    deletedRow.DeletedAt = null;
                    deletedRow.DeletedById = null;
                    deletedRow.AttendanceStatus = entry.AttendanceStatus;
                    deletedRow.WorkDescription = desc;
                    deletedRow.RecordedById = actorUserId;
                }
                else
                {
                    _context.WorkerAttendances.Add(new WorkerAttendance
                    {
                        ProjectId = input.ProjectId,
                        WorkerId = entry.WorkerId,
                        WorkDate = normalizedDate,
                        AttendanceStatus = entry.AttendanceStatus,
                        WorkDescription = desc,
                        RecordedById = actorUserId
                    });
                }
            }

            await _context.SaveChangesAsync(cancellationToken);

            if (tx != null)
            {
                await tx.CommitAsync(cancellationToken);
            }

            await _auditService.RecordAsync(
                actorUserId,
                "BulkMark",
                "WorkerAttendance",
                input.ProjectId,
                $"Recorded bulk attendance for {input.Entries.Count} worker(s) on project #{input.ProjectId} ({normalizedDate:yyyy-MM-dd}).",
                cancellationToken);

            return new LaborOperationResult(true, AffectedCount: input.Entries.Count);
        }
        finally
        {
            if (tx != null)
            {
                await tx.DisposeAsync();
            }
        }
    }

    public async Task<LaborOperationResult> RecordPaymentAsync(
        PaymentCreateInput input,
        int actorUserId,
        CancellationToken cancellationToken = default)
    {
        if (!AllowedPaymentStatuses.Contains(input.PaymentStatus))
        {
            return new LaborOperationResult(false, "Select a valid payment status (Pending or Paid).");
        }

        var attendance = await _context.WorkerAttendances
            .Include(a => a.Worker)
            .FirstOrDefaultAsync(a => a.Id == input.AttendanceId, cancellationToken);
        if (attendance == null || attendance.Worker == null)
        {
            return new LaborOperationResult(false, "Referenced attendance record does not exist.");
        }

        if (!string.Equals(attendance.AttendanceStatus, "Present", StringComparison.OrdinalIgnoreCase))
        {
            return new LaborOperationResult(
                false,
                $"Payment blocked: '{attendance.Worker.FullName}' has attendance status '{attendance.AttendanceStatus}' on {attendance.WorkDate:yyyy-MM-dd}. Only Present attendance records are payable.");
        }

        var existingPayment = await _context.WorkerPayments
            .IgnoreQueryFilters()
            .FirstOrDefaultAsync(p => p.AttendanceId == input.AttendanceId, cancellationToken);
        if (existingPayment != null && !existingPayment.IsDeleted)
        {
            return new LaborOperationResult(
                false,
                $"Duplicate payment blocked: a payment already exists for attendance #{attendance.Id}.");
        }

        var dailyRate = attendance.Worker.DailyRate;
        var amountOwed = dailyRate;
        var resolvedPaid = input.AmountPaid ?? (input.PaymentStatus == "Paid" ? amountOwed : 0m);

        if (resolvedPaid < 0m || resolvedPaid > amountOwed)
        {
            return new LaborOperationResult(
                false,
                $"Amount paid ({resolvedPaid:N2}) must be between 0 and amount owed ({amountOwed:N2}).");
        }

        var notes = string.IsNullOrWhiteSpace(input.Notes) ? null : input.Notes.Trim();
        int? paidBy = input.PaymentStatus == "Paid" ? actorUserId : null;
        WorkerPayment payment;

        if (existingPayment != null)
        {
            existingPayment.IsDeleted = false;
            existingPayment.DeletedAt = null;
            existingPayment.DeletedById = null;
            existingPayment.ProjectId = attendance.ProjectId;
            existingPayment.WorkerId = attendance.WorkerId;
            existingPayment.WorkDate = attendance.WorkDate;
            existingPayment.DailyRate = dailyRate;
            existingPayment.AmountOwed = amountOwed;
            existingPayment.AmountPaid = resolvedPaid;
            existingPayment.PaymentStatus = input.PaymentStatus;
            existingPayment.PaidById = paidBy;
            existingPayment.Notes = notes;
            payment = existingPayment;
        }
        else
        {
            payment = new WorkerPayment
            {
                ProjectId = attendance.ProjectId,
                WorkerId = attendance.WorkerId,
                AttendanceId = attendance.Id,
                WorkDate = attendance.WorkDate,
                DailyRate = dailyRate,
                AmountOwed = amountOwed,
                AmountPaid = resolvedPaid,
                PaymentStatus = input.PaymentStatus,
                PaidById = paidBy,
                Notes = notes
            };
            _context.WorkerPayments.Add(payment);
        }

        await _context.SaveChangesAsync(cancellationToken);

        await _auditService.RecordAsync(
            actorUserId,
            "Create",
            "WorkerPayment",
            payment.Id,
            $"Created {payment.PaymentStatus} wage payment #{payment.Id} for '{attendance.Worker.FullName}' (Owed: {amountOwed:N0}, Paid: {resolvedPaid:N0}).",
            cancellationToken);

        return new LaborOperationResult(true, EntityId: payment.Id, AffectedCount: 1);
    }

    public async Task<LaborOperationResult> UpdatePaymentAsync(
        int paymentId,
        PaymentUpdateInput input,
        int actorUserId,
        CancellationToken cancellationToken = default)
    {
        if (!AllowedPaymentStatuses.Contains(input.PaymentStatus))
        {
            return new LaborOperationResult(false, "Select a valid payment status (Pending or Paid).");
        }

        var payment = await _context.WorkerPayments
            .Include(p => p.Worker)
            .FirstOrDefaultAsync(p => p.Id == paymentId, cancellationToken);
        if (payment == null)
        {
            return new LaborOperationResult(false, "Worker payment record not found.");
        }

        if (input.AmountPaid < 0m || input.AmountPaid > payment.AmountOwed)
        {
            return new LaborOperationResult(
                false,
                $"Amount paid ({input.AmountPaid:N2}) cannot exceed amount owed ({payment.AmountOwed:N2}) or be negative.");
        }

        payment.AmountPaid = input.AmountPaid;
        payment.PaymentStatus = input.PaymentStatus;
        payment.PaidById = input.PaymentStatus == "Paid" ? actorUserId : null;
        payment.Notes = string.IsNullOrWhiteSpace(input.Notes) ? null : input.Notes.Trim();

        await _context.SaveChangesAsync(cancellationToken);

        await _auditService.RecordAsync(
            actorUserId,
            "Update",
            "WorkerPayment",
            payment.Id,
            $"Updated payment #{payment.Id} for '{payment.Worker?.FullName ?? $"Worker #{payment.WorkerId}"}' ({payment.PaymentStatus}, Paid: {payment.AmountPaid:N0}).",
            cancellationToken);

        return new LaborOperationResult(true, EntityId: payment.Id, AffectedCount: 1);
    }

    public async Task<LaborOperationResult> MarkPaymentPaidAsync(
        int paymentId,
        int actorUserId,
        CancellationToken cancellationToken = default)
    {
        var payment = await _context.WorkerPayments
            .Include(p => p.Worker)
            .FirstOrDefaultAsync(p => p.Id == paymentId, cancellationToken);
        if (payment == null)
        {
            return new LaborOperationResult(false, "Worker payment record not found.");
        }

        if (string.Equals(payment.PaymentStatus, "Paid", StringComparison.OrdinalIgnoreCase))
        {
            return new LaborOperationResult(false, "Payment is already settled as Paid.");
        }

        payment.AmountPaid = payment.AmountOwed;
        payment.PaymentStatus = "Paid";
        payment.PaidById = actorUserId;

        await _context.SaveChangesAsync(cancellationToken);

        await _auditService.RecordAsync(
            actorUserId,
            "MarkPaid",
            "WorkerPayment",
            payment.Id,
            $"Settled payment #{payment.Id} for '{payment.Worker?.FullName ?? $"Worker #{payment.WorkerId}"}' ({payment.AmountPaid:N0} RWF).",
            cancellationToken);

        return new LaborOperationResult(true, EntityId: payment.Id, AffectedCount: 1);
    }

    public async Task<LaborOperationResult> BatchSettlePaymentsAsync(
        IReadOnlyList<int> paymentIds,
        int actorUserId,
        IReadOnlyList<int>? scopedProjectIds = null,
        CancellationToken cancellationToken = default)
    {
        if (paymentIds == null || paymentIds.Count == 0)
        {
            return new LaborOperationResult(false, "Select at least one Pending payment to settle.");
        }

        var distinctIds = paymentIds.Distinct().ToList();
        var query = _context.WorkerPayments
            .Where(p => distinctIds.Contains(p.Id) && p.PaymentStatus == "Pending");

        if (scopedProjectIds != null)
        {
            query = query.Where(p => scopedProjectIds.Contains(p.ProjectId));
        }

        var pending = await query.ToListAsync(cancellationToken);
        if (pending.Count == 0)
        {
            return new LaborOperationResult(false, "No eligible Pending payments found for settlement.");
        }

        foreach (var p in pending)
        {
            p.AmountPaid = p.AmountOwed;
            p.PaymentStatus = "Paid";
            p.PaidById = actorUserId;
        }

        await _context.SaveChangesAsync(cancellationToken);

        var totalSettled = pending.Sum(p => p.AmountPaid);
        await _auditService.RecordAsync(
            actorUserId,
            "BatchSettle",
            "WorkerPayment",
            null,
            $"Batch-settled {pending.Count} Pending wage payment(s) totaling {totalSettled:N0} RWF.",
            cancellationToken);

        return new LaborOperationResult(true, AffectedCount: pending.Count);
    }

    public async Task<LaborOperationResult> DeletePaymentAsync(
        int paymentId,
        int actorUserId,
        CancellationToken cancellationToken = default)
    {
        var payment = await _context.WorkerPayments
            .Include(p => p.Worker)
            .FirstOrDefaultAsync(p => p.Id == paymentId, cancellationToken);
        if (payment == null)
        {
            return new LaborOperationResult(false, "Worker payment record not found.");
        }

        _context.SoftDelete(payment, actorUserId);
        await _context.SaveChangesAsync(cancellationToken);

        await _auditService.RecordAsync(
            actorUserId,
            "Delete",
            "WorkerPayment",
            payment.Id,
            $"Soft-deleted payment #{payment.Id} for '{payment.Worker?.FullName ?? $"Worker #{payment.WorkerId}"}'.",
            cancellationToken);

        return new LaborOperationResult(true, EntityId: payment.Id, AffectedCount: 1);
    }
}
