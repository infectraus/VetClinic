using System.ComponentModel.DataAnnotations;

namespace VetClinic.ViewModels;

public class CreateAppointmentViewModel
{
    [Range(1, int.MaxValue, ErrorMessage = "Please select a pet.")]
    [Display(Name = "Pet")]
    public int? PetId { get; set; }

    [Range(1, int.MaxValue, ErrorMessage = "Please select a service.")]
    [Display(Name = "Service")]
    public int? ServiceId { get; set; }

    [Range(1, int.MaxValue, ErrorMessage = "Please select a vet.")]
    [Display(Name = "Vet")]
    public int? VetId { get; set; }

    [Required(ErrorMessage = "Please pick a date.")]
    [DataType(DataType.Date)]
    [Display(Name = "Date")]
    public DateOnly? Date { get; set; }

    [Required(ErrorMessage = "Please pick a time.")]
    [Display(Name = "Time")]
    public string Time { get; set; } = string.Empty;

    [StringLength(500, ErrorMessage = "Note can be at most {1} characters.")]
    [DataType(DataType.MultilineText)]
    [Display(Name = "Complaint / Note")]
    public string? MemberNote { get; set; }
}
