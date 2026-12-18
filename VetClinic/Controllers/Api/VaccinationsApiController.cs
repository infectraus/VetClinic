using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VetClinic.Api;
using VetClinic.Data;
using VetClinic.Services;

namespace VetClinic.Controllers.Api;

/// <summary>A member's pets' vaccination schedule (read-only).</summary>
[ApiController]
[Route("api/vaccinations")]
[Authorize(AuthenticationSchemes = "Identity.Application,Identity.Bearer", Roles = Roles.Member)]
public class VaccinationsApiController : ControllerBase
{
    private readonly IAppointmentService _appointmentService;

    public VaccinationsApiController(IAppointmentService appointmentService) => _appointmentService = appointmentService;

    /// <summary>Vaccinations whose next dose falls within the given number of days, or is overdue.</summary>
    // GET api/vaccinations?days=30
    [HttpGet]
    public async Task<ActionResult<List<VaccinationDto>>> List(int days = 30)
    {
        if (days is < 1 or > 365)
            return BadRequest(new ErrorDto("Days must be between 1 and 365."));

        var memberId = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? string.Empty;
        var vaccinations = await _appointmentService.GetVaccinationScheduleAsync(memberId, days);
        return vaccinations
            .Select(v => new VaccinationDto(v.Id, v.PetId, v.Pet?.Name, v.VaccineName, v.DateGiven, v.NextDoseDate))
            .ToList();
    }
}
