using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VetClinic.Api;
using VetClinic.Data;
using VetClinic.Models;

namespace VetClinic.Controllers.Api;

/// <summary>Management reports built from LINQ queries over the appointment history (Admin only).</summary>
[ApiController]
[Route("api/reports")]
[Authorize(AuthenticationSchemes = "Identity.Application,Identity.Bearer", Roles = Roles.Admin)]
public class ReportsApiController : ControllerBase
{
    private readonly ApplicationDbContext _db;

    public ReportsApiController(ApplicationDbContext db) => _db = db;

    /// <summary>
    /// Appointment count and total revenue per service, counting only completed
    /// appointments (revenue is only realized once a service has actually been performed).
    /// </summary>
    // GET api/reports/revenue-by-service
    [HttpGet("revenue-by-service")]
    public async Task<ActionResult<List<ServiceRevenueDto>>> RevenueByService()
    {
        // Grouping and counting is done in SQL; the per-service price (needed for the
        // revenue total) is looked up afterwards since EF Core cannot translate an
        // aggregate that reaches back into a joined navigation's property.
        var counts = await _db.Appointments
            .Where(a => a.Status == AppointmentStatus.Completed)
            .GroupBy(a => a.ServiceId)
            .Select(g => new { ServiceId = g.Key, AppointmentCount = g.Count() })
            .ToListAsync();

        var services = await _db.Services.AsNoTracking()
            .Where(s => counts.Select(c => c.ServiceId).Contains(s.Id))
            .ToDictionaryAsync(s => s.Id);

        return counts
            .Select(c => new ServiceRevenueDto(c.ServiceId, services[c.ServiceId].Name,
                c.AppointmentCount, c.AppointmentCount * services[c.ServiceId].Price))
            .OrderByDescending(r => r.TotalRevenue)
            .ToList();
    }
}
