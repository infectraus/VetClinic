namespace VetClinic.Data;

/// <summary>Role names used throughout the system.</summary>
public static class Roles
{
    public const string Admin = "Admin";
    public const string Vet = "Vet";
    public const string Member = "Member";

    public static readonly string[] All = { Admin, Vet, Member };
}
