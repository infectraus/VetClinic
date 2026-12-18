using System.ComponentModel;
using System.Globalization;
using System.Security.Claims;
using System.Text.Json;
using System.Text.Encodings.Web;
using ModelContextProtocol.Server;
using VetClinic.Models;
using VetClinic.Services;

namespace VetClinic.Mcp;

/// <summary>
/// MCP tools an AI assistant can call. Uses the same IAppointmentService as the MVC
/// controllers and the REST API, and only ever returns the signed-in caller's own data.
/// </summary>
[McpServerToolType]
public class AppointmentMcpTools(IAppointmentService appointmentService, IHttpContextAccessor httpContextAccessor)
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
        WriteIndented = false
    };

    private string? UserId() =>
        httpContextAccessor.HttpContext?.User.FindFirstValue(ClaimTypes.NameIdentifier);

    private static string Json(object data) => JsonSerializer.Serialize(data, JsonOptions);

    private static string Error(string message) => Json(new { success = false, error = message });

    [McpServerTool(Name = "available_slots"), Description("Lists the free appointment start times for a given vet and service on a given day.")]
    public async Task<string> AvailableSlots(
        [Description("The vet's id")] int vetId,
        [Description("The service's id")] int serviceId,
        [Description("Day, in yyyy-MM-dd format (e.g. 2026-12-20)")] string date)
    {
        if (UserId() is null) return Error("You must be signed in to use this tool.");
        if (!DateOnly.TryParseExact(date, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var day))
            return Error("Date must be in yyyy-MM-dd format.");

        var slots = await appointmentService.GetAvailableSlotsAsync(vetId, serviceId, day);
        return Json(new { success = true, slots = slots.Select(s => s.ToString("HH:mm")) });
    }

    [McpServerTool(Name = "available_vets"), Description("For a given service and day, lists which vets are free and what times they're free at. Use this when the caller hasn't already picked a vet.")]
    public async Task<string> AvailableVets(
        [Description("The service's id")] int serviceId,
        [Description("Day, in yyyy-MM-dd format (e.g. 2026-12-20)")] string date)
    {
        if (UserId() is null) return Error("You must be signed in to use this tool.");
        if (!DateOnly.TryParseExact(date, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var day))
            return Error("Date must be in yyyy-MM-dd format.");

        var options = await appointmentService.GetAvailableVetsForServiceAsync(serviceId, day);
        return Json(new
        {
            success = true,
            vets = options.Select(o => new
            {
                o.VetId,
                o.VetName,
                slots = o.AvailableSlots.Select(s => s.ToString("HH:mm"))
            })
        });
    }

    [McpServerTool(Name = "my_appointments"), Description("Lists the signed-in member's own appointments. Status: Pending, Approved, Rejected, Completed, Cancelled (empty for all).")]
    public async Task<string> MyAppointments([Description("Optional status filter")] string? status = null)
    {
        var memberId = UserId();
        if (memberId is null) return Error("You must be signed in to use this tool.");

        AppointmentStatus? filter = null;
        if (!string.IsNullOrWhiteSpace(status))
        {
            if (!Enum.TryParse<AppointmentStatus>(status, true, out var parsed)) return Error("Invalid status value.");
            filter = parsed;
        }

        var appointments = await appointmentService.GetMemberAppointmentsAsync(memberId, filter);
        return Json(new
        {
            success = true,
            appointments = appointments.Select(a => new
            {
                a.Id,
                a.PetId,
                a.ServiceId,
                a.VetId,
                start = a.StartTime.ToString("yyyy-MM-dd HH:mm"),
                end = a.EndTime.ToString("yyyy-MM-dd HH:mm"),
                status = a.Status.ToString()
            })
        });
    }

    [McpServerTool(Name = "vaccination_schedule"), Description("Lists the signed-in member's pets' vaccinations whose next dose is due within the given number of days (or already overdue).")]
    public async Task<string> VaccinationSchedule([Description("How many days ahead to look (1-365, default 30)")] int days = 30)
    {
        var memberId = UserId();
        if (memberId is null) return Error("You must be signed in to use this tool.");
        if (days is < 1 or > 365) return Error("Days must be between 1 and 365.");

        var vaccinations = await appointmentService.GetVaccinationScheduleAsync(memberId, days);
        return Json(new
        {
            success = true,
            vaccinations = vaccinations.Select(v => new
            {
                v.Id,
                pet = v.Pet?.Name,
                vaccine = v.VaccineName,
                nextDose = v.NextDoseDate?.ToString("yyyy-MM-dd")
            })
        });
    }

    [McpServerTool(Name = "pet_vaccination_history"), Description("Returns one specific pet's full vaccination history, past and upcoming, matched by the pet's name. Use this for questions like 'when is Pamuk's next vaccine?'.")]
    public async Task<string> PetVaccinationHistory([Description("The pet's name, e.g. 'Pamuk'")] string petName)
    {
        var memberId = UserId();
        if (memberId is null) return Error("You must be signed in to use this tool.");

        var pet = await appointmentService.FindMemberPetByNameAsync(memberId, petName);
        if (pet is null) return Error($"No pet named '{petName}' was found for your account.");

        var history = await appointmentService.GetVaccinationHistoryAsync(memberId, pet.Id);
        return Json(new
        {
            success = true,
            pet = pet.Name,
            vaccinations = history.Select(v => new
            {
                v.Id,
                vaccine = v.VaccineName,
                dateGiven = v.DateGiven.ToString("yyyy-MM-dd"),
                nextDose = v.NextDoseDate?.ToString("yyyy-MM-dd")
            })
        });
    }

    [McpServerTool(Name = "create_appointment"), Description("Books a Pending appointment for the signed-in member's own pet. This tool writes data.")]
    public async Task<string> CreateAppointment(
        [Description("The pet's id (must belong to the signed-in member)")] int petId,
        [Description("The service's id")] int serviceId,
        [Description("The vet's id")] int vetId,
        [Description("Start time, in yyyy-MM-dd HH:mm format")] string start,
        [Description("Optional complaint / note")] string? memberNote = null)
    {
        var memberId = UserId();
        if (memberId is null) return Error("You must be signed in to use this tool.");
        if (!DateTime.TryParseExact(start, "yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture, DateTimeStyles.None, out var time))
            return Error("Start must be in yyyy-MM-dd HH:mm format.");

        var result = await appointmentService.CreateAsync(memberId, petId, serviceId, vetId, time, memberNote);
        return result.Success
            ? Json(new { success = true, appointmentId = result.Appointment!.Id, status = result.Appointment.Status.ToString() })
            : Error(result.Error ?? "Could not create the appointment.");
    }

    [McpServerTool(Name = "cancel_appointment"), Description("Cancels the signed-in member's own appointment. This tool writes data.")]
    public async Task<string> CancelAppointment([Description("The id of the appointment to cancel")] int appointmentId)
    {
        var memberId = UserId();
        if (memberId is null) return Error("You must be signed in to use this tool.");

        var result = await appointmentService.CancelAsync(appointmentId, memberId);
        return result.Success
            ? Json(new { success = true, appointmentId, status = result.Appointment!.Status.ToString() })
            : Error(result.Error ?? "Could not cancel the appointment.");
    }
}
