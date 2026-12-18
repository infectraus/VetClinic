using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VetClinic.Api;
using VetClinic.Data;
using VetClinic.Services;

namespace VetClinic.Controllers.Api;

/// <summary>Vets and their available appointment slots (public, read-only).</summary>
[ApiController]
[Route("api/vets")]
public class VetsApiController : ControllerBase
{
    private readonly ApplicationDbContext _db;
    private readonly IAppointmentService _appointmentService;

    public VetsApiController(ApplicationDbContext db, IAppointmentService appointmentService)
    {
        _db = db;
        _appointmentService = appointmentService;
    }

    /// <summary>Lists active vets. Filters: search (first/last name), serviceId, specialty.</summary>
    // GET api/vets?serviceId=2&specialty=Surgery
    [HttpGet]
    public async Task<ActionResult<List<VetDto>>> List(string? search, int? serviceId, string? specialty)
    {
        var query = _db.Vets.AsNoTracking().Where(v => v.IsActive);

        if (!string.IsNullOrWhiteSpace(search))
            query = query.Where(v => v.FirstName.Contains(search) || v.LastName.Contains(search));
        if (serviceId != null)
            query = query.Where(v => v.Services.Any(s => s.Id == serviceId));
        if (!string.IsNullOrWhiteSpace(specialty))
            query = query.Where(v => v.Specialties.Any(s => s.Name.Contains(specialty)));

        return await query
            .OrderBy(v => v.FirstName).ThenBy(v => v.LastName)
            .Select(v => new VetDto(v.Id, v.FirstName + " " + v.LastName, v.Title,
                v.Specialties.Select(s => s.Name).ToList(),
                v.Services.Select(s => s.Name).ToList()))
            .ToListAsync();
    }

    // GET api/vets/3
    [HttpGet("{id:int}")]
    public async Task<ActionResult<VetDto>> Get(int id)
    {
        var vet = await _db.Vets.AsNoTracking()
            .Where(v => v.Id == id && v.IsActive)
            .Select(v => new VetDto(v.Id, v.FirstName + " " + v.LastName, v.Title,
                v.Specialties.Select(s => s.Name).ToList(),
                v.Services.Select(s => s.Name).ToList()))
            .FirstOrDefaultAsync();
        return vet is null ? NotFound(new ErrorDto("Vet not found.")) : vet;
    }

    /// <summary>Free appointment start times (HH:mm) for a vet and service on the given day.</summary>
    // GET api/vets/3/available-slots?serviceId=1&date=2026-12-21
    [HttpGet("{id:int}/available-slots")]
    public async Task<ActionResult<List<string>>> AvailableSlots(int id, int serviceId, DateOnly date)
    {
        if (!await _db.Vets.AnyAsync(v => v.Id == id && v.IsActive))
            return NotFound(new ErrorDto("Vet not found."));
        if (!await _db.Services.AnyAsync(s => s.Id == serviceId && s.IsActive))
            return NotFound(new ErrorDto("Service not found."));
        if (date < DateOnly.FromDateTime(DateTime.Today))
            return BadRequest(new ErrorDto("Cannot select a date in the past."));

        var slots = await _appointmentService.GetAvailableSlotsAsync(id, serviceId, date);
        return slots.Select(s => s.ToString("HH:mm")).ToList();
    }
}
