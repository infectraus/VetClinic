using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace VetClinic.Models;

/// <summary>A pet belonging to a member (owner).</summary>
public class Pet : IValidatableObject
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Pet's name is required.")]
    [StringLength(50, ErrorMessage = "Name can be at most {1} characters.")]
    [Display(Name = "Name")]
    public string Name { get; set; } = string.Empty;

    [Required(ErrorMessage = "Species is required.")]
    [Display(Name = "Species")]
    public PetSpecies Species { get; set; }

    [StringLength(50, ErrorMessage = "Breed can be at most {1} characters.")]
    [Display(Name = "Breed")]
    public string? Breed { get; set; }

    [Display(Name = "Gender")]
    public PetGender Gender { get; set; } = PetGender.Unknown;

    [Required(ErrorMessage = "Date of birth is required.")]
    [DataType(DataType.Date)]
    [Display(Name = "Date of Birth")]
    public DateOnly DateOfBirth { get; set; }

    [Required(ErrorMessage = "Weight is required.")]
    [Range(typeof(decimal), "0.01", "1000", ErrorMessage = "Weight must be between {1} and {2} kg.")]
    [Column(TypeName = "decimal(6,2)")]
    [Display(Name = "Weight (kg)")]
    public decimal Weight { get; set; }

    [StringLength(500, ErrorMessage = "Notes can be at most {1} characters.")]
    [DataType(DataType.MultilineText)]
    [Display(Name = "Notes")]
    public string? Notes { get; set; }

    /// <summary>Relative path under wwwroot/uploads/pets for an optional photo.</summary>
    [Display(Name = "Photo")]
    public string? PhotoPath { get; set; }

    /// <summary>
    /// The owner's user Id. Not bound from the form; assigned in the controller
    /// from the signed-in user (prevents registering a pet for someone else).
    /// </summary>
    [Display(Name = "Owner")]
    public string OwnerId { get; set; } = string.Empty;

    public ApplicationUser? Owner { get; set; }

    public ICollection<Vaccination> Vaccinations { get; set; } = new List<Vaccination>();

    public ICollection<Appointment> Appointments { get; set; } = new List<Appointment>();

    /// <summary>Age in whole years, as of today.</summary>
    [NotMapped]
    [Display(Name = "Age")]
    public int Age
    {
        get
        {
            var today = DateOnly.FromDateTime(DateTime.Today);
            var age = today.Year - DateOfBirth.Year;
            if (DateOfBirth > today.AddYears(-age)) age--;
            return Math.Max(age, 0);
        }
    }

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        var today = DateOnly.FromDateTime(DateTime.Today);
        if (DateOfBirth > today)
        {
            yield return new ValidationResult(
                "Date of birth cannot be in the future.",
                new[] { nameof(DateOfBirth) });
        }
        else if (DateOfBirth < today.AddYears(-100))
        {
            yield return new ValidationResult(
                "Date of birth is not valid.",
                new[] { nameof(DateOfBirth) });
        }
    }
}
