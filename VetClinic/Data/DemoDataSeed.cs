using Microsoft.EntityFrameworkCore;
using VetClinic.Models;

namespace VetClinic.Data;

/// <summary>
/// Adds sample services, specialties, vets and availability so the booking screen
/// isn't empty on first run. Only runs when the relevant tables are empty; records
/// can be edited or removed from the Admin panel afterwards.
/// </summary>
public static class DemoDataSeed
{
    public static async Task RunAsync(ApplicationDbContext db)
    {
        if (!await db.Services.AnyAsync())
        {
            db.Services.AddRange(
                new Service { Name = "General Checkup", Description = "General health checkup and examination.", DurationMinutes = 30, Price = 350m },
                new Service { Name = "Vaccination", Description = "Combination, rabies and other routine vaccines.", DurationMinutes = 15, Price = 250m },
                new Service { Name = "Blood Test", Description = "Blood sample collection and analysis.", DurationMinutes = 20, Price = 450m },
                new Service { Name = "Dental Care", Description = "Tartar cleaning and oral examination.", DurationMinutes = 45, Price = 800m },
                new Service { Name = "Spay/Neuter", Description = "Surgical spay/neuter operation.", DurationMinutes = 90, Price = 2500m });
            await db.SaveChangesAsync();
        }

        if (await db.Vets.AnyAsync()) return;

        var services = await db.Services.ToDictionaryAsync(s => s.Name);
        var internalMedicine = await db.Specialties.FirstOrDefaultAsync(s => s.Name == "Internal Medicine")
                       ?? new Specialty { Name = "Internal Medicine" };
        var surgery = await db.Specialties.FirstOrDefaultAsync(s => s.Name == "Surgery")
                      ?? new Specialty { Name = "Surgery" };

        var vet1 = new Vet
        {
            FirstName = "Ayse", LastName = "Yilmaz", Title = "DVM",
            Bio = "Focuses on internal medicine for cats and dogs."
        };
        vet1.Specialties.Add(internalMedicine);
        foreach (var name in new[] { "General Checkup", "Vaccination", "Blood Test" })
            if (services.TryGetValue(name, out var s)) vet1.Services.Add(s);

        var vet2 = new Vet
        {
            FirstName = "Mehmet", LastName = "Demir", Title = "DVM",
            Bio = "Surgical procedures and dental health."
        };
        vet2.Specialties.Add(surgery);
        foreach (var name in new[] { "General Checkup", "Dental Care", "Spay/Neuter" })
            if (services.TryGetValue(name, out var s)) vet2.Services.Add(s);

        foreach (var vet in new[] { vet1, vet2 })
        {
            foreach (var day in new[] { DayOfWeek.Monday, DayOfWeek.Tuesday, DayOfWeek.Wednesday, DayOfWeek.Thursday, DayOfWeek.Friday })
            {
                vet.Availabilities.Add(new Availability { Day = day, StartTime = new TimeOnly(9, 0), EndTime = new TimeOnly(12, 0) });
                vet.Availabilities.Add(new Availability { Day = day, StartTime = new TimeOnly(13, 0), EndTime = new TimeOnly(17, 0) });
            }
            vet.Availabilities.Add(new Availability { Day = DayOfWeek.Saturday, StartTime = new TimeOnly(10, 0), EndTime = new TimeOnly(14, 0) });
        }

        db.Vets.AddRange(vet1, vet2);
        await db.SaveChangesAsync();
    }
}
