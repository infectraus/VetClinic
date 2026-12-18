using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using VetClinic.Models;

namespace VetClinic.Data;

/// <summary>
/// The application's EF Core database context (code-first, SQLite).
/// Identity tables (AspNetUsers, AspNetRoles ...) come from IdentityDbContext;
/// clinic tables and their relationships are configured below with the Fluent API.
/// </summary>
public class ApplicationDbContext : IdentityDbContext<ApplicationUser>
{
    public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
        : base(options)
    {
    }

    public DbSet<Service> Services => Set<Service>();
    public DbSet<Vet> Vets => Set<Vet>();
    public DbSet<Specialty> Specialties => Set<Specialty>();
    public DbSet<Availability> Availabilities => Set<Availability>();
    public DbSet<WorkingHours> WorkingHours => Set<WorkingHours>();
    public DbSet<Pet> Pets => Set<Pet>();
    public DbSet<Vaccination> Vaccinations => Set<Vaccination>();
    public DbSet<Appointment> Appointments => Set<Appointment>();
    public DbSet<ExaminationNote> ExaminationNotes => Set<ExaminationNote>();

    protected override void ConfigureConventions(ModelConfigurationBuilder configurationBuilder)
    {
        // SQLite has no native decimal type; values are stored as double (REAL) so that
        // LINQ ordering/filtering on decimal columns (e.g. filtering by price) still works.
        configurationBuilder.Properties<decimal>().HaveConversion<double>();
    }

    protected override void OnModelCreating(ModelBuilder builder)
    {
        // Identity tables must be configured by the base class first.
        base.OnModelCreating(builder);

        // ---------- ApplicationUser -> Pet : one-to-many ----------
        builder.Entity<Pet>(e =>
        {
            e.HasOne(p => p.Owner)
             .WithMany(u => u.Pets)
             .HasForeignKey(p => p.OwnerId)
             .IsRequired()
             // If a user is deleted, their pets and history should not silently disappear.
             .OnDelete(DeleteBehavior.Restrict);

            e.HasIndex(p => new { p.OwnerId, p.Name });
        });

        // ---------- Pet -> Vaccination : one-to-many ----------
        builder.Entity<Vaccination>(e =>
        {
            e.HasOne(v => v.Pet)
             .WithMany(p => p.Vaccinations)
             .HasForeignKey(v => v.PetId)
             .OnDelete(DeleteBehavior.Cascade);

            // Used by the upcoming-dose vaccination schedule query.
            e.HasIndex(v => v.NextDoseDate);
        });

        // ---------- Vet ----------
        builder.Entity<Vet>(e =>
        {
            // A vet record is optionally linked to a login account (one-to-one).
            e.HasOne(v => v.User)
             .WithOne(u => u.Vet)
             .HasForeignKey<Vet>(v => v.UserId)
             .OnDelete(DeleteBehavior.SetNull);

            // Vet <-> Specialty : many-to-many
            e.HasMany(v => v.Specialties)
             .WithMany(s => s.Vets)
             .UsingEntity(j => j.ToTable("VetSpecialties"));

            // Vet <-> Service : many-to-many (services the vet can perform)
            e.HasMany(v => v.Services)
             .WithMany(s => s.Vets)
             .UsingEntity(j => j.ToTable("VetServices"));
        });

        builder.Entity<Specialty>()
               .HasIndex(s => s.Name)
               .IsUnique();

        builder.Entity<Service>()
               .HasIndex(s => s.Name)
               .IsUnique();

        // ---------- Vet -> Availability : one-to-many ----------
        builder.Entity<Availability>(e =>
        {
            e.HasOne(a => a.Vet)
             .WithMany(v => v.Availabilities)
             .HasForeignKey(a => a.VetId)
             .OnDelete(DeleteBehavior.Cascade);

            e.HasIndex(a => new { a.VetId, a.Day });
        });

        // ---------- Clinic working hours : one record per day ----------
        builder.Entity<WorkingHours>()
               .HasIndex(w => w.Day)
               .IsUnique();

        // ---------- Appointment ----------
        builder.Entity<Appointment>(e =>
        {
            // Appointment history is kept: a pet, service or vet with appointments
            // cannot be deleted.
            e.HasOne(a => a.Pet)
             .WithMany(p => p.Appointments)
             .HasForeignKey(a => a.PetId)
             .OnDelete(DeleteBehavior.Restrict);

            e.HasOne(a => a.Service)
             .WithMany(s => s.Appointments)
             .HasForeignKey(a => a.ServiceId)
             .OnDelete(DeleteBehavior.Restrict);

            e.HasOne(a => a.Vet)
             .WithMany(v => v.Appointments)
             .HasForeignKey(a => a.VetId)
             .OnDelete(DeleteBehavior.Restrict);

            // Overlap checks query a vet's appointments within a time range.
            e.HasIndex(a => new { a.VetId, a.StartTime });
            e.HasIndex(a => a.Status);
        });

        // ---------- Appointment -> ExaminationNote : one-to-one ----------
        builder.Entity<ExaminationNote>(e =>
        {
            e.HasOne(n => n.Appointment)
             .WithOne(a => a.ExaminationNote)
             .HasForeignKey<ExaminationNote>(n => n.AppointmentId)
             .OnDelete(DeleteBehavior.Cascade);
        });
    }
}
