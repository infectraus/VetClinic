using System.ComponentModel.DataAnnotations;

namespace VetClinic.Models;

/// <summary>Lifecycle status of an appointment. Created as Pending; approved or rejected by the Admin or assigned Vet.</summary>
public enum AppointmentStatus
{
    [Display(Name = "Pending")]
    Pending = 0,

    [Display(Name = "Approved")]
    Approved = 1,

    [Display(Name = "Rejected")]
    Rejected = 2,

    [Display(Name = "Completed")]
    Completed = 3,

    [Display(Name = "Cancelled")]
    Cancelled = 4
}

/// <summary>Pet species accepted by the clinic.</summary>
public enum PetSpecies
{
    [Display(Name = "Cat")]
    Cat = 0,

    [Display(Name = "Dog")]
    Dog = 1,

    [Display(Name = "Bird")]
    Bird = 2,

    [Display(Name = "Rabbit")]
    Rabbit = 3,

    [Display(Name = "Rodent")]
    Rodent = 4,

    [Display(Name = "Reptile")]
    Reptile = 5,

    [Display(Name = "Other")]
    Other = 6
}

/// <summary>Pet gender.</summary>
public enum PetGender
{
    [Display(Name = "Unknown")]
    Unknown = 0,

    [Display(Name = "Female")]
    Female = 1,

    [Display(Name = "Male")]
    Male = 2
}
