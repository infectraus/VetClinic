using VetClinic.Models;

namespace VetClinic.Services;

/// <summary>Result of a service operation: the Appointment on success, an error message otherwise.</summary>
public record AppointmentResult(bool Success, string? Error = null, Appointment? Appointment = null)
{
    public static AppointmentResult Ok(Appointment appointment) => new(true, null, appointment);
    public static AppointmentResult Fail(string error) => new(false, error);
}

/// <summary>A vet who can perform a given service, together with their free slots on a given day.</summary>
public record VetAvailabilityOption(int VetId, string VetName, List<DateTime> AvailableSlots);

/// <summary>
/// Appointment business rules. MVC controllers, the REST API and the MCP server all
/// use this service, so the rules live in exactly one place.
/// </summary>
public interface IAppointmentService
{
    /// <summary>
    /// Returns the free start times for the given vet and service on the given day
    /// (clinic working hours, vet availability and existing appointments are all considered).
    /// </summary>
    Task<List<DateTime>> GetAvailableSlotsAsync(int vetId, int serviceId, DateOnly date);

    /// <summary>
    /// For a given service and day, finds every active vet who performs that service and
    /// has at least one free slot, together with those slots. Lets a caller ask "who's
    /// free for this service today" without already knowing which vet to check.
    /// </summary>
    Task<List<VetAvailabilityOption>> GetAvailableVetsForServiceAsync(int serviceId, DateOnly date);

    /// <summary>Checks whether the given slot is valid; returns the reason if it isn't.</summary>
    Task<string?> GetConflictReasonAsync(int vetId, int serviceId, DateTime start, int? excludeAppointmentId = null);

    /// <summary>Creates a Pending appointment for the member's own pet.</summary>
    Task<AppointmentResult> CreateAsync(string memberId, int petId, int serviceId, int vetId,
        DateTime start, string? memberNote);

    /// <summary>Approves an appointment (Admin or the assigned vet).</summary>
    Task<AppointmentResult> ApproveAsync(int appointmentId, string userId, bool isAdmin);

    /// <summary>Rejects an appointment (Admin or the assigned vet).</summary>
    Task<AppointmentResult> RejectAsync(int appointmentId, string userId, bool isAdmin, string? reason);

    /// <summary>A member cancels their own appointment.</summary>
    Task<AppointmentResult> CancelAsync(int appointmentId, string memberId);

    /// <summary>Marks an approved appointment as completed (Admin or the assigned vet).</summary>
    Task<AppointmentResult> CompleteAsync(int appointmentId, string userId, bool isAdmin);

    /// <summary>Lists only the member's own appointments.</summary>
    Task<List<Appointment>> GetMemberAppointmentsAsync(string memberId, AppointmentStatus? status = null);

    /// <summary>Lists the appointments of the vet linked to this user account.</summary>
    Task<List<Appointment>> GetVetAppointmentsAsync(string userId, AppointmentStatus? status = null);

    /// <summary>Lists all appointments (Admin).</summary>
    Task<List<Appointment>> GetAllAppointmentsAsync(AppointmentStatus? status = null);

    /// <summary>Writes or updates the examination note for a completed appointment (Admin or the assigned vet).</summary>
    Task<AppointmentResult> SaveExaminationNoteAsync(int appointmentId, string userId, bool isAdmin,
        string diagnosis, string? treatment, string? prescription, decimal? measuredWeight);

    /// <summary>Lists the member's pets' vaccinations whose next dose falls within the given number of days (or is overdue).</summary>
    Task<List<Vaccination>> GetVaccinationScheduleAsync(string memberId, int days);

    /// <summary>
    /// Full vaccination history (past and upcoming) for the member's pets, newest first;
    /// optionally restricted to a single pet.
    /// </summary>
    Task<List<Vaccination>> GetVaccinationHistoryAsync(string memberId, int? petId = null);

    /// <summary>Finds one of the member's own pets by name (case-insensitive); null if no match.</summary>
    Task<Pet?> FindMemberPetByNameAsync(string memberId, string petName);

    /// <summary>Fetches an appointment; checks ownership/authorization, returns null if unauthorized.</summary>
    Task<Appointment?> GetAsync(int appointmentId, string userId, bool isAdmin);
}
