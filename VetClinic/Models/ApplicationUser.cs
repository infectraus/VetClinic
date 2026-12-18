using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.AspNetCore.Identity;

namespace VetClinic.Models;

/// <summary>
/// The application's Identity user. Members (pet owners), vets and the admin are all
/// represented by this class; role separation is handled via Identity roles.
/// </summary>
public class ApplicationUser : IdentityUser
{
    [Required(ErrorMessage = "First name is required.")]
    [StringLength(50, ErrorMessage = "First name can be at most {1} characters.")]
    [Display(Name = "First Name")]
    public string FirstName { get; set; } = string.Empty;

    [Required(ErrorMessage = "Last name is required.")]
    [StringLength(50, ErrorMessage = "Last name can be at most {1} characters.")]
    [Display(Name = "Last Name")]
    public string LastName { get; set; } = string.Empty;

    [Display(Name = "Registered On")]
    public DateTime RegisteredAt { get; set; } = DateTime.Now;

    [NotMapped]
    [Display(Name = "Full Name")]
    public string FullName => $"{FirstName} {LastName}";

    /// <summary>Pets owned by this member.</summary>
    public ICollection<Pet> Pets { get; set; } = new List<Pet>();

    /// <summary>If this user is a vet, the linked Vet record (otherwise null).</summary>
    public Vet? Vet { get; set; }
}
