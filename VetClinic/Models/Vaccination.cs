using System.ComponentModel.DataAnnotations;

namespace VetClinic.Models;

/// <summary>A vaccination record applied to a pet.</summary>
public class Vaccination : IValidatableObject
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Please select a pet.")]
    [Display(Name = "Pet")]
    public int PetId { get; set; }

    public Pet? Pet { get; set; }

    [Required(ErrorMessage = "Vaccine name is required.")]
    [StringLength(100, MinimumLength = 2, ErrorMessage = "Vaccine name must be {2}-{1} characters.")]
    [Display(Name = "Vaccine Name")]
    public string VaccineName { get; set; } = string.Empty;

    [Required(ErrorMessage = "Date given is required.")]
    [DataType(DataType.Date)]
    [Display(Name = "Date Given")]
    public DateOnly DateGiven { get; set; }

    [DataType(DataType.Date)]
    [Display(Name = "Next Dose Date")]
    public DateOnly? NextDoseDate { get; set; }

    [StringLength(500, ErrorMessage = "Notes can be at most {1} characters.")]
    [DataType(DataType.MultilineText)]
    [Display(Name = "Notes")]
    public string? Notes { get; set; }

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (DateGiven > DateOnly.FromDateTime(DateTime.Today))
        {
            yield return new ValidationResult(
                "Date given cannot be in the future.",
                new[] { nameof(DateGiven) });
        }

        if (NextDoseDate.HasValue && NextDoseDate.Value <= DateGiven)
        {
            yield return new ValidationResult(
                "Next dose date must be after the date given.",
                new[] { nameof(NextDoseDate) });
        }
    }
}
