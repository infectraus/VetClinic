using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VetClinic.Api;
using VetClinic.Data;

namespace VetClinic.Controllers.Api;

/// <summary>Clinic services (public, read-only).</summary>
[ApiController]
[Route("api/services")]
public class ServicesApiController : ControllerBase
{
    private readonly ApplicationDbContext _db;

    public ServicesApiController(ApplicationDbContext db) => _db = db;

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
}
