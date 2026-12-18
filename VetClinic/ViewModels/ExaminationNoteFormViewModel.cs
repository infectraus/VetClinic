using System.ComponentModel.DataAnnotations;

namespace VetClinic.ViewModels;

public class ExaminationNoteFormViewModel
{
    public int AppointmentId { get; set; }

    [Required(ErrorMessage = "Diagnosis is required.")]
    [StringLength(1000)]
    [DataType(DataType.MultilineText)]
    [Display(Name = "Diagnosis / Findings")]
    public string Diagnosis { get; set; } = string.Empty;

    [StringLength(1000)]
    [DataType(DataType.MultilineText)]
    [Display(Name = "Treatment Given")]
    public string? Treatment { get; set; }

    [StringLength(500)]
    [DataType(DataType.MultilineText)]
    [Display(Name = "Prescription")]
    public string? Prescription { get; set; }

    [Range(typeof(decimal), "0.01", "1000", ErrorMessage = "Weight must be between 0.01 and 1000 kg.")]
    [Display(Name = "Measured Weight (kg)")]
    public decimal? MeasuredWeight { get; set; }
}
