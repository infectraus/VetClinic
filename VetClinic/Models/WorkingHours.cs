using System.ComponentModel.DataAnnotations;

namespace VetClinic.Models;

/// <summary>
/// The clinic's weekly working hours. One record per day; appointments cannot
/// fall outside these hours.
/// </summary>
public class WorkingHours : IValidatableObject
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Day is required.")]
    [Display(Name = "Day")]
    public DayOfWeek Day { get; set; }

    [DataType(DataType.Time)]
    [Display(Name = "Opens At")]
    public TimeOnly OpenTime { get; set; } = new(9, 0);

    [DataType(DataType.Time)]
    [Display(Name = "Closes At")]
    public TimeOnly CloseTime { get; set; } = new(18, 0);

    [Display(Name = "Closed?")]
    public bool IsClosed { get; set; }

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (!IsClosed && CloseTime <= OpenTime)
        {
            yield return new ValidationResult(
                "Closing time must be after opening time.",
                new[] { nameof(CloseTime) });
        }
    }
}
