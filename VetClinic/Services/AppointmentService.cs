using Microsoft.EntityFrameworkCore;
using VetClinic.Data;
using VetClinic.Models;

namespace VetClinic.Services;

public class AppointmentService : IAppointmentService
{
    // Step used when suggesting available slots (minutes).
    private const int SlotStepMinutes = 15;

    // Statuses that occupy a time slot for overlap purposes.
    private static readonly AppointmentStatus[] ActiveStatuses = { AppointmentStatus.Pending, AppointmentStatus.Approved };

    private readonly ApplicationDbContext _db;

    public AppointmentService(ApplicationDbContext db) => _db = db;

    public async Task<List<DateTime>> GetAvailableSlotsAsync(int vetId, int serviceId, DateOnly date)
    {
        var result = new List<DateTime>();

        var service = await _db.Services.AsNoTracking().FirstOrDefaultAsync(s => s.Id == serviceId && s.IsActive);
        if (service is null) return result;

        var day = date.DayOfWeek;
        var workingHours = await _db.WorkingHours.AsNoTracking().FirstOrDefaultAsync(w => w.Day == day);
        if (workingHours is null || workingHours.IsClosed) return result;

        var availabilities = await _db.Availabilities.AsNoTracking()
            .Where(a => a.VetId == vetId && a.Day == day)
            .ToListAsync();

        var dayStart = date.ToDateTime(TimeOnly.MinValue);
        var dayEnd = dayStart.AddDays(1);
        var existing = await _db.Appointments.AsNoTracking()
            .Where(a => a.VetId == vetId
                        && ActiveStatuses.Contains(a.Status)
                        && a.StartTime < dayEnd && a.EndTime > dayStart)
            .Select(a => new { a.StartTime, a.EndTime })
            .ToListAsync();

        var now = DateTime.Now;
        var duration = TimeSpan.FromMinutes(service.DurationMinutes);

        foreach (var availability in availabilities)
        {
            // The window is clipped to the intersection with the clinic's working hours.
            var start = availability.StartTime > workingHours.OpenTime ? availability.StartTime : workingHours.OpenTime;
            var end = availability.EndTime < workingHours.CloseTime ? availability.EndTime : workingHours.CloseTime;

            var slot = date.ToDateTime(start);
            var windowEnd = date.ToDateTime(end);

            while (slot + duration <= windowEnd)
            {
                var slotEnd = slot + duration;
                var overlaps = existing.Any(a => a.StartTime < slotEnd && a.EndTime > slot);
                if (!overlaps && slot > now && !result.Contains(slot))
                    result.Add(slot);
                slot = slot.AddMinutes(SlotStepMinutes);
            }
        }

        return result.OrderBy(s => s).ToList();
    }

    public async Task<List<VetAvailabilityOption>> GetAvailableVetsForServiceAsync(int serviceId, DateOnly date)
    {
        var vets = await _db.Vets.AsNoTracking()
            .Where(v => v.IsActive && v.Services.Any(s => s.Id == serviceId))
            .OrderBy(v => v.FirstName).ThenBy(v => v.LastName)
            .ToListAsync();

        var options = new List<VetAvailabilityOption>();
        foreach (var vet in vets)
        {
            var slots = await GetAvailableSlotsAsync(vet.Id, serviceId, date);
            if (slots.Count > 0)
                options.Add(new VetAvailabilityOption(vet.Id, vet.FullName, slots));
        }

        return options;
    }

    public async Task<string?> GetConflictReasonAsync(int vetId, int serviceId, DateTime start, int? excludeAppointmentId = null)
    {
        if (start <= DateTime.Now)
            return "Cannot book an appointment in the past.";

        var service = await _db.Services.AsNoTracking().FirstOrDefaultAsync(s => s.Id == serviceId);
        if (service is null || !service.IsActive)
            return "The selected service was not found or is inactive.";

        var vet = await _db.Vets.AsNoTracking()
            .Include(v => v.Services)
            .FirstOrDefaultAsync(v => v.Id == vetId);
        if (vet is null || !vet.IsActive)
            return "The selected vet was not found or is inactive.";

        if (!vet.Services.Any(s => s.Id == serviceId))
            return "The selected vet does not perform this service.";

        var end = start.AddMinutes(service.DurationMinutes);
        if (end.Date != start.Date)
            return "An appointment cannot run past midnight.";

        var day = start.DayOfWeek;
        var startTime = TimeOnly.FromDateTime(start);
        var endTime = TimeOnly.FromDateTime(end);

        // 1) Clinic working hours
        var workingHours = await _db.WorkingHours.AsNoTracking().FirstOrDefaultAsync(w => w.Day == day);
        if (workingHours is null || workingHours.IsClosed)
            return "The clinic is closed on the selected day.";
        if (startTime < workingHours.OpenTime || endTime > workingHours.CloseTime)
            return $"The appointment must be within clinic hours ({workingHours.OpenTime:HH\\:mm}-{workingHours.CloseTime:HH\\:mm}).";

        // 2) Vet availability (the whole appointment must fit in a single availability window)
        var isAvailable = await _db.Availabilities.AsNoTracking()
            .AnyAsync(a => a.VetId == vetId && a.Day == day
                           && a.StartTime <= startTime && a.EndTime >= endTime);
        if (!isAvailable)
            return "The vet is not available at the selected time.";

        // 3) Overlap with existing appointments (including the service duration)
        var overlaps = await _db.Appointments.AsNoTracking()
            .AnyAsync(a => a.VetId == vetId
                           && a.Id != excludeAppointmentId
                           && ActiveStatuses.Contains(a.Status)
                           && a.StartTime < end && a.EndTime > start);
        if (overlaps)
            return "The vet already has another appointment at this time.";

        return null;
    }

    public async Task<AppointmentResult> CreateAsync(string memberId, int petId, int serviceId, int vetId,
        DateTime start, string? memberNote)
    {
        // Ownership check: the pet must belong to the member booking the appointment.
        var ownsPet = await _db.Pets.AsNoTracking()
            .AnyAsync(p => p.Id == petId && p.OwnerId == memberId);
        if (!ownsPet)
            return AppointmentResult.Fail("The selected pet does not belong to you.");

        // Enforce the length limit even for requests that don't come through a form (e.g. MCP).
        if (memberNote?.Trim().Length > 500)
            return AppointmentResult.Fail("Note can be at most 500 characters.");

        var reason = await GetConflictReasonAsync(vetId, serviceId, start);
        if (reason is not null)
            return AppointmentResult.Fail(reason);

        var duration = await _db.Services.Where(s => s.Id == serviceId).Select(s => s.DurationMinutes).FirstAsync();

        var appointment = new Appointment
        {
            PetId = petId,
            ServiceId = serviceId,
            VetId = vetId,
            StartTime = start,
            EndTime = start.AddMinutes(duration),
            Status = AppointmentStatus.Pending,
            MemberNote = string.IsNullOrWhiteSpace(memberNote) ? null : memberNote.Trim(),
            CreatedAt = DateTime.Now
        };

        _db.Appointments.Add(appointment);
        await _db.SaveChangesAsync();
        return AppointmentResult.Ok(appointment);
    }

    public async Task<AppointmentResult> ApproveAsync(int appointmentId, string userId, bool isAdmin)
    {
        var (appointment, error) = await GetManageableAppointmentAsync(appointmentId, userId, isAdmin);
        if (appointment is null) return AppointmentResult.Fail(error!);

        if (appointment.Status != AppointmentStatus.Pending)
            return AppointmentResult.Fail("Only pending appointments can be approved.");

        // Re-check for conflicts at approval time too (another appointment may have been approved meanwhile).
        var reason = await GetConflictReasonAsync(appointment.VetId, appointment.ServiceId, appointment.StartTime, appointment.Id);
        if (reason is not null)
            return AppointmentResult.Fail(reason);

        appointment.Status = AppointmentStatus.Approved;
        appointment.RejectionReason = null;
        await _db.SaveChangesAsync();
        return AppointmentResult.Ok(appointment);
    }

    public async Task<AppointmentResult> RejectAsync(int appointmentId, string userId, bool isAdmin, string? reason)
    {
        var (appointment, error) = await GetManageableAppointmentAsync(appointmentId, userId, isAdmin);
        if (appointment is null) return AppointmentResult.Fail(error!);

        if (appointment.Status != AppointmentStatus.Pending)
            return AppointmentResult.Fail("Only pending appointments can be rejected.");

        if (reason?.Trim().Length > 300)
            return AppointmentResult.Fail("Rejection reason can be at most 300 characters.");

        appointment.Status = AppointmentStatus.Rejected;
        appointment.RejectionReason = string.IsNullOrWhiteSpace(reason) ? null : reason.Trim();
        await _db.SaveChangesAsync();
        return AppointmentResult.Ok(appointment);
    }

    public async Task<AppointmentResult> CancelAsync(int appointmentId, string memberId)
    {
        var appointment = await _db.Appointments
            .Include(a => a.Pet)
            .FirstOrDefaultAsync(a => a.Id == appointmentId);

        // Someone else's appointment behaves as "not found" (don't leak existence by guessing an id).
        if (appointment?.Pet is null || appointment.Pet.OwnerId != memberId)
            return AppointmentResult.Fail("Appointment not found.");

        if (appointment.Status is not (AppointmentStatus.Pending or AppointmentStatus.Approved))
            return AppointmentResult.Fail("This appointment cannot be cancelled.");

        appointment.Status = AppointmentStatus.Cancelled;
        await _db.SaveChangesAsync();
        return AppointmentResult.Ok(appointment);
    }

    public async Task<AppointmentResult> CompleteAsync(int appointmentId, string userId, bool isAdmin)
    {
        var (appointment, error) = await GetManageableAppointmentAsync(appointmentId, userId, isAdmin);
        if (appointment is null) return AppointmentResult.Fail(error!);

        if (appointment.Status != AppointmentStatus.Approved)
            return AppointmentResult.Fail("Only approved appointments can be completed.");

        appointment.Status = AppointmentStatus.Completed;
        await _db.SaveChangesAsync();
        return AppointmentResult.Ok(appointment);
    }

    public async Task<AppointmentResult> SaveExaminationNoteAsync(int appointmentId, string userId, bool isAdmin,
        string diagnosis, string? treatment, string? prescription, decimal? measuredWeight)
    {
        var appointment = await _db.Appointments
            .Include(a => a.Vet)
            .Include(a => a.ExaminationNote)
            .FirstOrDefaultAsync(a => a.Id == appointmentId);
        if (appointment is null)
            return AppointmentResult.Fail("Appointment not found.");

        if (!isAdmin && appointment.Vet?.UserId != userId)
            return AppointmentResult.Fail("You do not have permission to manage this appointment.");

        if (appointment.Status != AppointmentStatus.Completed)
            return AppointmentResult.Fail("An examination note can only be written for a completed appointment.");

        diagnosis = (diagnosis ?? string.Empty).Trim();
        treatment = string.IsNullOrWhiteSpace(treatment) ? null : treatment.Trim();
        prescription = string.IsNullOrWhiteSpace(prescription) ? null : prescription.Trim();

        if (diagnosis.Length == 0) return AppointmentResult.Fail("Diagnosis / findings is required.");
        if (diagnosis.Length > 1000) return AppointmentResult.Fail("Diagnosis can be at most 1000 characters.");
        if (treatment?.Length > 1000) return AppointmentResult.Fail("Treatment can be at most 1000 characters.");
        if (prescription?.Length > 500) return AppointmentResult.Fail("Prescription can be at most 500 characters.");
        if (measuredWeight is <= 0 or > 1000) return AppointmentResult.Fail("Weight must be between 0.01 and 1000 kg.");

        var note = appointment.ExaminationNote;
        if (note is null)
        {
            note = new ExaminationNote { AppointmentId = appointment.Id };
            _db.ExaminationNotes.Add(note);
        }

        note.Diagnosis = diagnosis;
        note.Treatment = treatment;
        note.Prescription = prescription;
        note.MeasuredWeight = measuredWeight;
        await _db.SaveChangesAsync();
        return AppointmentResult.Ok(appointment);
    }

    public async Task<List<Vaccination>> GetVaccinationScheduleAsync(string memberId, int days)
    {
        var limit = DateOnly.FromDateTime(DateTime.Today).AddDays(days);
        return await _db.Vaccinations
            .Where(v => v.Pet!.OwnerId == memberId
                        && v.NextDoseDate != null
                        && v.NextDoseDate <= limit)
            .Include(v => v.Pet)
            .AsNoTracking()
            .OrderBy(v => v.NextDoseDate)
            .ToListAsync();
    }

    public async Task<List<Vaccination>> GetVaccinationHistoryAsync(string memberId, int? petId = null)
    {
        var query = _db.Vaccinations.Where(v => v.Pet!.OwnerId == memberId);
        if (petId != null)
            query = query.Where(v => v.PetId == petId);

        return await query
            .Include(v => v.Pet)
            .AsNoTracking()
            .OrderByDescending(v => v.DateGiven)
            .ToListAsync();
    }

    public async Task<Pet?> FindMemberPetByNameAsync(string memberId, string petName) =>
        await _db.Pets.AsNoTracking()
            .FirstOrDefaultAsync(p => p.OwnerId == memberId && p.Name.ToLower() == petName.ToLower());

    public Task<List<Appointment>> GetMemberAppointmentsAsync(string memberId, AppointmentStatus? status = null) =>
        ListAsync(_db.Appointments.Where(a => a.Pet!.OwnerId == memberId), status);

    public async Task<List<Appointment>> GetVetAppointmentsAsync(string userId, AppointmentStatus? status = null)
    {
        var vetId = await _db.Vets.AsNoTracking()
            .Where(v => v.UserId == userId)
            .Select(v => (int?)v.Id)
            .FirstOrDefaultAsync();
        if (vetId is null) return new List<Appointment>();

        return await ListAsync(_db.Appointments.Where(a => a.VetId == vetId), status);
    }

    public Task<List<Appointment>> GetAllAppointmentsAsync(AppointmentStatus? status = null) =>
        ListAsync(_db.Appointments, status);

    public async Task<Appointment?> GetAsync(int appointmentId, string userId, bool isAdmin)
    {
        var appointment = await _db.Appointments
            .Include(a => a.Pet)
            .Include(a => a.Service)
            .Include(a => a.Vet)
            .Include(a => a.ExaminationNote)
            .AsNoTracking()
            .FirstOrDefaultAsync(a => a.Id == appointmentId);
        if (appointment is null) return null;

        if (isAdmin) return appointment;
        if (appointment.Pet?.OwnerId == userId) return appointment;
        if (appointment.Vet?.UserId == userId) return appointment;
        return null;
    }

    private static async Task<List<Appointment>> ListAsync(IQueryable<Appointment> query, AppointmentStatus? status)
    {
        if (status is not null)
            query = query.Where(a => a.Status == status);

        return await query
            .Include(a => a.Pet)
            .Include(a => a.Service)
            .Include(a => a.Vet)
            .AsNoTracking()
            .OrderByDescending(a => a.StartTime)
            .ToListAsync();
    }

    /// <summary>An appointment can only be managed by the Admin or the vet it is assigned to.</summary>
    private async Task<(Appointment? Appointment, string? Error)> GetManageableAppointmentAsync(int appointmentId, string userId, bool isAdmin)
    {
        var appointment = await _db.Appointments
            .Include(a => a.Vet)
            .FirstOrDefaultAsync(a => a.Id == appointmentId);
        if (appointment is null)
            return (null, "Appointment not found.");

        if (!isAdmin && appointment.Vet?.UserId != userId)
            return (null, "You do not have permission to manage this appointment.");

        return (appointment, null);
    }
}
