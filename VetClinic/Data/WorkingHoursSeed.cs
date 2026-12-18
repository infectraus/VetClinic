using Microsoft.EntityFrameworkCore;
using VetClinic.Models;

namespace VetClinic.Data;

/// <summary>
/// Seeds the clinic's default working hours. Without these records the clinic is
/// considered closed every day and no appointment can be booked. Does nothing if
/// the table already has records.
/// </summary>
public static class WorkingHoursSeed
{
    public static async Task RunAsync(ApplicationDbContext db)
    {
        if (await db.WorkingHours.AnyAsync()) return;

        foreach (var day in Enum.GetValues<DayOfWeek>())
        {
            var isSaturday = day == DayOfWeek.Saturday;
            db.WorkingHours.Add(new WorkingHours
            {
                Day = day,
                OpenTime = new TimeOnly(isSaturday ? 10 : 9, 0),
                CloseTime = new TimeOnly(isSaturday ? 14 : 18, 0),
                IsClosed = day == DayOfWeek.Sunday
            });
        }

        await db.SaveChangesAsync();
    }
}
