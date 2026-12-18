using System.ComponentModel.DataAnnotations;

namespace VetClinic.Api;

// Data classes returned / accepted by the REST API (entities are never exposed directly)

public record ServiceDto(int Id, string Name, string? Description, int DurationMinutes, decimal Price);

public record VetDto(int Id, string FullName, string? Title, List<string> Specialties, List<string> Services);

/// <summary>A vet who is free for a given service on a given day, with their open time slots.</summary>
public record VetAvailabilityDto(int VetId, string VetName, List<string> AvailableTimes);

public record AppointmentDto(int Id, int PetId, string? PetName, int ServiceId, string? ServiceName,
    int VetId, string? VetName, DateTime Start, DateTime End, string Status,
    string? MemberNote, string? RejectionReason);

public record VaccinationDto(int Id, int PetId, string? PetName, string VaccineName,
    DateOnly DateGiven, DateOnly? NextDoseDate);

public record ExaminationNoteDto(string Diagnosis, string? Treatment, string? Prescription, decimal? MeasuredWeight);

/// <summary>Service revenue report row: appointment count + total revenue, grouped by service.</summary>
public record ServiceRevenueDto(int ServiceId, string ServiceName, int AppointmentCount, decimal TotalRevenue);

/// <summary>POST /api/appointments body.</summary>
public class CreateAppointmentRequest
{
    [Range(1, int.MaxValue, ErrorMessage = "Please select a pet.")]
    public int PetId { get; set; }

    [Range(1, int.MaxValue, ErrorMessage = "Please select a service.")]
    public int ServiceId { get; set; }

    [Range(1, int.MaxValue, ErrorMessage = "Please select a vet.")]
    public int VetId { get; set; }

    [Required(ErrorMessage = "Start time is required.")]
    public DateTime? Start { get; set; }

    [StringLength(500, ErrorMessage = "Note can be at most {1} characters.")]
    public string? MemberNote { get; set; }
}

/// <summary>PUT /api/appointments/{id}/examination-note body.</summary>
public class ExaminationNoteRequest
{
    [Required(ErrorMessage = "Diagnosis is required.")]
    [StringLength(1000)]
    public string Diagnosis { get; set; } = string.Empty;

    [StringLength(1000)]
    public string? Treatment { get; set; }

    [StringLength(500)]
    public string? Prescription { get; set; }

    [Range(typeof(decimal), "0.01", "1000", ErrorMessage = "Weight must be between 0.01 and 1000 kg.")]
    public decimal? MeasuredWeight { get; set; }
}

/// <summary>Error response body.</summary>
public record ErrorDto(string Error);
