using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VetClinic.Api;
using VetClinic.Data;
using VetClinic.Services;

namespace VetClinic.Controllers.Api;

/// <summary>Clinic services (public, read-only).</summary>
[ApiController]
[Route("api/services")]
public class ServicesApiController : ControllerBase
{
    private readonly ApplicationDbContext _db;
    private readonly IAppointmentService _appointmentService;

    public ServicesApiController(ApplicationDbContext db, IAppointmentService appointmentService)
    {
        _db = db;
        _appointmentService = appointmentService;
    }

    /// <summary>Lists active services. Filters: search, minPrice, maxPrice, maxDuration (min).</summary>
    // GET api/services?search=vaccination&maxPrice=500
    [HttpGet]
    public async Task<ActionResult<List<ServiceDto>>> List(string? search, decimal? minPrice, decimal? maxPrice, int? maxDuration)
    {
        if (minPrice < 0 || maxPrice < 0 || maxDuration < 0 || (minPrice > maxPrice))
            return BadRequest(new ErrorDto("Filter values are invalid."));

        var query = _db.Services.AsNoTracking().Where(s => s.IsActive);

        if (!string.IsNullOrWhiteSpace(search))
            query = query.Where(s => s.Name.Contains(search));
        if (minPrice != null)
            query = query.Where(s => s.Price >= minPrice);
        if (maxPrice != null)
            query = query.Where(s => s.Price <= maxPrice);
        if (maxDuration != null)
            query = query.Where(s => s.DurationMinutes <= maxDuration);

        return await query
            .OrderBy(s => s.Name)
            .Select(s => new ServiceDto(s.Id, s.Name, s.Description, s.DurationMinutes, s.Price))
            .ToListAsync();
    }

    // GET api/services/3
    [HttpGet("{id:int}")]
    public async Task<ActionResult<ServiceDto>> Get(int id)
    {
        var service = await _db.Services.AsNoTracking()
            .Where(s => s.Id == id && s.IsActive)
            .Select(s => new ServiceDto(s.Id, s.Name, s.Description, s.DurationMinutes, s.Price))
            .FirstOrDefaultAsync();
        return service is null ? NotFound(new ErrorDto("Service not found.")) : service;
    }

    /// <summary>
    /// For a given service and day, lists which active vets have at least one free slot,
    /// together with those slots. Answers "who's free for this service today" without the
    /// caller already knowing which vet to check.
    /// </summary>
    // GET api/services/3/available-vets?date=2026-12-21
    [HttpGet("{id:int}/available-vets")]
    public async Task<ActionResult<List<VetAvailabilityDto>>> AvailableVets(int id, DateOnly date)
    {
        if (!await _db.Services.AnyAsync(s => s.Id == id && s.IsActive))
            return NotFound(new ErrorDto("Service not found."));
        if (date < DateOnly.FromDateTime(DateTime.Today))
            return BadRequest(new ErrorDto("Cannot select a date in the past."));

        var options = await _appointmentService.GetAvailableVetsForServiceAsync(id, date);
        return options
            .Select(o => new VetAvailabilityDto(o.VetId, o.VetName, o.AvailableSlots.Select(s => s.ToString("HH:mm")).ToList()))
            .ToList();
    }
}
