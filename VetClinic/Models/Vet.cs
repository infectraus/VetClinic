using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace VetClinic.Models;

/// <summary>A veterinarian working at the clinic.</summary>
public class Vet
{
    public int Id { get; set; }

    [Required(ErrorMessage = "First name is required.")]
    [StringLength(50, ErrorMessage = "First name can be at most {1} characters.")]
    [Display(Name = "First Name")]
    public string FirstName { get; set; } = string.Empty;

    [Required(ErrorMessage = "Last name is required.")]
    [StringLength(50, ErrorMessage = "Last name can be at most {1} characters.")]
    [Display(Name = "Last Name")]
    public string LastName { get; set; } = string.Empty;

    [StringLength(30, ErrorMessage = "Title can be at most {1} characters.")]
    [Display(Name = "Title")]
    public string? Title { get; set; } = "DVM";

    [Phone(ErrorMessage = "Enter a valid phone number.")]
    [StringLength(20)]
    [Display(Name = "Phone")]
    public string? Phone { get; set; }

    [EmailAddress(ErrorMessage = "Enter a valid email address.")]
    [StringLength(100)]
    [Display(Name = "Email")]
    public string? Email { get; set; }

    [StringLength(1000, ErrorMessage = "Bio can be at most {1} characters.")]
    [DataType(DataType.MultilineText)]
    [Display(Name = "Bio")]
    public string? Bio { get; set; }

    [Display(Name = "Active?")]
    public bool IsActive { get; set; } = true;

    /// <summary>The Identity account this vet signs in with (Vet role). May be null if no account has been created yet.</summary>
    [Display(Name = "Login Account")]
    public string? UserId { get; set; }

    public ApplicationUser? User { get; set; }

    [NotMapped]
    [Display(Name = "Vet")]
    public string FullName => $"{Title} {FirstName} {LastName}".Trim();

    public ICollection<Specialty> Specialties { get; set; } = new List<Specialty>();

    /// <summary>Services this vet is able to perform (many-to-many).</summary>
    public ICollection<Service> Services { get; set; } = new List<Service>();

    /// <summary>Weekly availability slots.</summary>
    public ICollection<Availability> Availabilities { get; set; } = new List<Availability>();

    public ICollection<Appointment> Appointments { get; set; } = new List<Appointment>();
}
