using System.ComponentModel.DataAnnotations;

namespace VetClinic.Models;

/// <summary>
/// An appointment booked for a pet, service and vet. The end time is computed by the
/// service layer from the service's duration, and checked for overlap against the
/// vet's availability and existing appointments.
/// </summary>
public class Appointment
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Please select a pet.")]
    [Display(Name = "Pet")]
    public int PetId { get; set; }

    public Pet? Pet { get; set; }

    [Required(ErrorMessage = "Please select a service.")]
    [Display(Name = "Service")]
    public int ServiceId { get; set; }

    public Service? Service { get; set; }

    [Required(ErrorMessage = "Please select a vet.")]
    [Display(Name = "Vet")]
    public int VetId { get; set; }

    public Vet? Vet { get; set; }

    [Required(ErrorMessage = "Appointment date and time is required.")]
    [DataType(DataType.DateTime)]
    [Display(Name = "Start")]
    public DateTime StartTime { get; set; }

    /// <summary>StartTime + Service.DurationMinutes (assigned by the service layer).</summary>
    [DataType(DataType.DateTime)]
    [Display(Name = "End")]
    public DateTime EndTime { get; set; }

    [Display(Name = "Status")]
    public AppointmentStatus Status { get; set; } = AppointmentStatus.Pending;

    [StringLength(500, ErrorMessage = "Note can be at most {1} characters.")]
    [DataType(DataType.MultilineText)]
    [Display(Name = "Complaint / Note")]
    public string? MemberNote { get; set; }

    [StringLength(300, ErrorMessage = "Rejection reason can be at most {1} characters.")]
    [Display(Name = "Rejection Reason")]
    public string? RejectionReason { get; set; }

    [Display(Name = "Created At")]
    public DateTime CreatedAt { get; set; } = DateTime.Now;

    /// <summary>Examination note for a completed appointment (one-to-one).</summary>
    public ExaminationNote? ExaminationNote { get; set; }
}
