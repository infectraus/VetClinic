using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace VetClinic.Areas.Admin.ViewModels;

/// <summary>Add/edit vet form: personal info plus service and specialty selections.</summary>
public class VetFormViewModel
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

    [Display(Name = "Services Provided")]
    public List<int> SelectedServiceIds { get; set; } = new();

    [Display(Name = "Specialties")]
    public List<int> SelectedSpecialtyIds { get; set; } = new();

    // Options shown on the form (not posted back)
    public List<SelectListItem> Services { get; set; } = new();
    public List<SelectListItem> Specialties { get; set; } = new();
}
