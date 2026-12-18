using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VetClinic.Api;
using VetClinic.Data;
using VetClinic.Services;

namespace VetClinic.Controllers.Api;

/// <summary>A member's pets' vaccination records (read-only).</summary>
[ApiController]
[Route("api/vaccinations")]
[Authorize(AuthenticationSchemes = "Identity.Application,Identity.Bearer", Roles = Roles.Member)]
public class VaccinationsApiController : ControllerBase
{
    private readonly IAppointmentService _appointmentService;

    public VaccinationsApiController(IAppointmentService appointmentService) => _appointmentService = appointmentService;

    /// <summary>
    /// With <c>petId</c>: full vaccination history (past and upcoming) for that pet.
    /// Without it: vaccinations across all of the member's pets whose next dose falls
    /// within <c>days</c> (or is overdue).
    /// </summary>
    // GET api/vaccinations?petId=3
    // GET api/vaccinations?days=30
    [HttpGet]
    public async Task<ActionResult<List<VaccinationDto>>> List(int? petId, int? days)
    {
        var memberId = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? string.Empty;

        if (petId != null)
        {
            var history = await _appointmentService.GetVaccinationHistoryAsync(memberId, petId);
            return history
                .Select(v => new VaccinationDto(v.Id, v.PetId, v.Pet?.Name, v.VaccineName, v.DateGiven, v.NextDoseDate))
                .ToList();
        }

        var window = days ?? 30;
        if (window is < 1 or > 365)
            return BadRequest(new ErrorDto("Days must be between 1 and 365."));

        var upcoming = await _appointmentService.GetVaccinationScheduleAsync(memberId, window);
        return upcoming
            .Select(v => new VaccinationDto(v.Id, v.PetId, v.Pet?.Name, v.VaccineName, v.DateGiven, v.NextDoseDate))
            .ToList();
    }
}
