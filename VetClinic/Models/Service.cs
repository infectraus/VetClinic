using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace VetClinic.Models;

/// <summary>A service offered by the clinic (examination, vaccination, spaying, etc.).</summary>
public class Service
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Service name is required.")]
    [StringLength(100, MinimumLength = 2, ErrorMessage = "Service name must be {2}-{1} characters.")]
    [Display(Name = "Service Name")]
    public string Name { get; set; } = string.Empty;

    [StringLength(500, ErrorMessage = "Description can be at most {1} characters.")]
    [Display(Name = "Description")]
    public string? Description { get; set; }

    /// <summary>Duration of the service; used when checking appointment overlaps.</summary>
    [Required(ErrorMessage = "Duration is required.")]
    [Range(5, 480, ErrorMessage = "Duration must be between {1} and {2} minutes.")]
    [Display(Name = "Duration (min)")]
    public int DurationMinutes { get; set; }

    [Required(ErrorMessage = "Price is required.")]
    [Range(typeof(decimal), "0", "100000", ErrorMessage = "Price must be between {1} and {2}.")]
    [DataType(DataType.Currency)]
    [Column(TypeName = "decimal(10,2)")]
    [Display(Name = "Price")]
    public decimal Price { get; set; }

    [Display(Name = "Active?")]
    public bool IsActive { get; set; } = true;

    /// <summary>Vets who can perform this service (many-to-many).</summary>
    public ICollection<Vet> Vets { get; set; } = new List<Vet>();

    public ICollection<Appointment> Appointments { get; set; } = new List<Appointment>();
}
