using System.ComponentModel.DataAnnotations;

namespace VetClinic.Models;

/// <summary>
/// The examination note a vet writes for a completed appointment.
/// Each appointment has at most one examination note.
/// </summary>
public class ExaminationNote
{
    public int Id { get; set; }

    [Required]
    [Display(Name = "Appointment")]
    public int AppointmentId { get; set; }

    public Appointment? Appointment { get; set; }

    [Required(ErrorMessage = "Diagnosis / findings is required.")]
    [StringLength(1000, ErrorMessage = "Diagnosis can be at most {1} characters.")]
    [DataType(DataType.MultilineText)]
    [Display(Name = "Diagnosis / Findings")]
    public string Diagnosis { get; set; } = string.Empty;

    [StringLength(1000, ErrorMessage = "Treatment can be at most {1} characters.")]
    [DataType(DataType.MultilineText)]
    [Display(Name = "Treatment Given")]
    public string? Treatment { get; set; }

    [StringLength(500, ErrorMessage = "Prescription can be at most {1} characters.")]
    [DataType(DataType.MultilineText)]
    [Display(Name = "Prescription")]
    public string? Prescription { get; set; }

    [Range(typeof(decimal), "0.01", "1000", ErrorMessage = "Weight must be between {1} and {2} kg.")]
    [System.ComponentModel.DataAnnotations.Schema.Column(TypeName = "decimal(6,2)")]
    [Display(Name = "Measured Weight (kg)")]
    public decimal? MeasuredWeight { get; set; }

    [Display(Name = "Written At")]
    public DateTime CreatedAt { get; set; } = DateTime.Now;
}
