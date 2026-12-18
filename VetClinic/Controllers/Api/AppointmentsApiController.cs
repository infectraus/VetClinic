using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VetClinic.Api;
using VetClinic.Data;
using VetClinic.Models;
using VetClinic.Services;

namespace VetClinic.Controllers.Api;

/// <summary>
/// Appointment REST API. Called with either cookie or Bearer auth; uses the same
/// IAppointmentService as the MVC controllers and the MCP server. A caller only ever
/// sees the appointments they're authorized for.
/// </summary>
[ApiController]
[Route("api/appointments")]
[Authorize(AuthenticationSchemes = "Identity.Application,Identity.Bearer")]
public class AppointmentsApiController : ControllerBase
{
    private readonly IAppointmentService _appointmentService;

    public AppointmentsApiController(IAppointmentService appointmentService) => _appointmentService = appointmentService;

    private string UserId => User.FindFirstValue(ClaimTypes.NameIdentifier) ?? string.Empty;
    private bool IsAdmin => User.IsInRole(Roles.Admin);

    internal static AppointmentDto Map(Appointment a) => new(a.Id, a.PetId, a.Pet?.Name, a.ServiceId, a.Service?.Name,
        a.VetId, a.Vet?.FullName, a.StartTime, a.EndTime, a.Status.ToString(),
        a.MemberNote, a.RejectionReason);

    /// <summary>Maps a business-rule error to the right HTTP status (404, 403 or 409).</summary>
    private ActionResult MapError(AppointmentResult result)
    {
        var error = result.Error ?? "The operation could not be completed.";
        if (error.Contains("not found")) return NotFound(new ErrorDto(error));
        if (error.Contains("permission")) return StatusCode(StatusCodes.Status403Forbidden, new ErrorDto(error));
        return Conflict(new ErrorDto(error));
    }

    /// <summary>Appointments the caller can see (member: their own, vet: their own, admin: all).</summary>
    // GET api/appointments?status=Pending&start=2026-12-20&end=2026-12-31
    [HttpGet]
    public async Task<ActionResult<List<AppointmentDto>>> List(AppointmentStatus? status, DateTime? start, DateTime? end)
    {
        if (start > end)
            return BadRequest(new ErrorDto("Start date cannot be after end date."));

        var list = IsAdmin ? await _appointmentService.GetAllAppointmentsAsync(status)
            : User.IsInRole(Roles.Vet) ? await _appointmentService.GetVetAppointmentsAsync(UserId, status)
            : await _appointmentService.GetMemberAppointmentsAsync(UserId, status);

        return list
            .Where(a => start == null || a.StartTime >= start)
            .Where(a => end == null || a.StartTime <= end)
            .Select(Map)
            .ToList();
    }

    // GET api/appointments/5
    [HttpGet("{id:int}")]
    public async Task<ActionResult<AppointmentDto>> Get(int id)
    {
        // Returns 404 for an unauthorized caller too; existence is not leaked.
        var appointment = await _appointmentService.GetAsync(id, UserId, IsAdmin);
        return appointment is null ? NotFound(new ErrorDto("Appointment not found.")) : Map(appointment);
    }

    /// <summary>A member books a Pending appointment for their own pet.</summary>
    // POST api/appointments
    [HttpPost]
    [Authorize(Roles = Roles.Member)]
    public async Task<ActionResult<AppointmentDto>> Create(CreateAppointmentRequest request)
    {
        var result = await _appointmentService.CreateAsync(UserId, request.PetId, request.ServiceId,
            request.VetId, request.Start!.Value, request.MemberNote);
        if (!result.Success)
            return BadRequest(new ErrorDto(result.Error ?? "Could not create the appointment."));

        var appointment = await _appointmentService.GetAsync(result.Appointment!.Id, UserId, false);
        return CreatedAtAction(nameof(Get), new { id = result.Appointment.Id }, Map(appointment!));
    }

    // POST api/appointments/5/cancel
    [HttpPost("{id:int}/cancel")]
    [Authorize(Roles = Roles.Member)]
    public async Task<ActionResult> Cancel(int id)
    {
        var result = await _appointmentService.CancelAsync(id, UserId);
        return result.Success ? NoContent() : MapError(result);
    }

    // POST api/appointments/5/approve
    [HttpPost("{id:int}/approve")]
    [Authorize(Roles = $"{Roles.Admin},{Roles.Vet}")]
    public async Task<ActionResult> Approve(int id)
    {
        var result = await _appointmentService.ApproveAsync(id, UserId, IsAdmin);
        return result.Success ? NoContent() : MapError(result);
    }

    // POST api/appointments/5/reject?rejectionReason=...
    [HttpPost("{id:int}/reject")]
    [Authorize(Roles = $"{Roles.Admin},{Roles.Vet}")]
    public async Task<ActionResult> Reject(int id, string? rejectionReason)
    {
        var result = await _appointmentService.RejectAsync(id, UserId, IsAdmin, rejectionReason);
        return result.Success ? NoContent() : MapError(result);
    }

    // POST api/appointments/5/complete
    [HttpPost("{id:int}/complete")]
    [Authorize(Roles = $"{Roles.Admin},{Roles.Vet}")]
    public async Task<ActionResult> Complete(int id)
    {
        var result = await _appointmentService.CompleteAsync(id, UserId, IsAdmin);
        return result.Success ? NoContent() : MapError(result);
    }

    // PUT api/appointments/5/examination-note
    [HttpPut("{id:int}/examination-note")]
    [Authorize(Roles = $"{Roles.Admin},{Roles.Vet}")]
    public async Task<ActionResult> ExaminationNote(int id, ExaminationNoteRequest request)
    {
        var result = await _appointmentService.SaveExaminationNoteAsync(id, UserId, IsAdmin,
            request.Diagnosis, request.Treatment, request.Prescription, request.MeasuredWeight);
        if (result.Success) return NoContent();
        // Writing a note for an appointment that isn't completed is a state conflict (409).
        return MapError(result);
    }
}
