using System.ComponentModel.DataAnnotations;

namespace VetClinic.Models;

/// <summary>
/// A vet's weekly availability window (e.g. Monday 09:00-12:00). Multiple windows
/// per day are allowed.
/// </summary>
public class Availability : IValidatableObject
{
    public int Id { get; set; }

    [Required]
    [Display(Name = "Vet")]
    public int VetId { get; set; }

    public Vet? Vet { get; set; }

    [Required(ErrorMessage = "Day is required.")]
    [Display(Name = "Day")]
    public DayOfWeek Day { get; set; }

    [Required(ErrorMessage = "Start time is required.")]
    [DataType(DataType.Time)]
    [Display(Name = "Start Time")]
    public TimeOnly StartTime { get; set; }

    [Required(ErrorMessage = "End time is required.")]
    [DataType(DataType.Time)]
    [Display(Name = "End Time")]
    public TimeOnly EndTime { get; set; }

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (EndTime <= StartTime)
        {
            yield return new ValidationResult(
                "End time must be after start time.",
                new[] { nameof(EndTime) });
        }
    }
}
