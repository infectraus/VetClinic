using System.ComponentModel.DataAnnotations;

namespace VetClinic.Models;

/// <summary>A vet's area of specialty (internal medicine, surgery, exotic animals, etc.).</summary>
public class Specialty
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Specialty name is required.")]
    [StringLength(100, MinimumLength = 2, ErrorMessage = "Specialty name must be {2}-{1} characters.")]
    [Display(Name = "Specialty")]
    public string Name { get; set; } = string.Empty;

    [StringLength(300, ErrorMessage = "Description can be at most {1} characters.")]
    [Display(Name = "Description")]
    public string? Description { get; set; }

    /// <summary>Vets who have this specialty (many-to-many).</summary>
    public ICollection<Vet> Vets { get; set; } = new List<Vet>();
}
