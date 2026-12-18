using System.Globalization;
using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using VetClinic.Data;
using VetClinic.Models;
using VetClinic.Services;
using VetClinic.ViewModels;

namespace VetClinic.Controllers;

/// <summary>
/// Appointment booking and management. Members book appointments and see their own;
/// Admin and vets approve/reject/complete them. Business rules live in
/// IAppointmentService; the controller only handles authorization and redirects.
/// The user Id always comes from the session, never trusted from the URL.
/// </summary>
[Authorize]
public class AppointmentController : Controller
{
    private readonly IAppointmentService _appointmentService;
    private readonly ApplicationDbContext _context;

    public AppointmentController(IAppointmentService appointmentService, ApplicationDbContext context)
    {
        _appointmentService = appointmentService;
        _context = context;
    }

    private string UserId => User.FindFirstValue(ClaimTypes.NameIdentifier) ?? string.Empty;
    private bool IsAdmin => User.IsInRole(Roles.Admin);

    // GET: Appointment  (the member's own appointments)
    [Authorize(Roles = Roles.Member)]
    public async Task<IActionResult> Index(AppointmentStatus? status)
    {
        ViewBag.SelectedStatus = status;
        var appointments = await _appointmentService.GetMemberAppointmentsAsync(UserId, status);
        return View(appointments);
    }

    // GET: Appointment/Manage  (Admin: all appointments, Vet: their own)
    [Authorize(Roles = $"{Roles.Admin},{Roles.Vet}")]
    public async Task<IActionResult> Manage(AppointmentStatus? status)
    {
        ViewBag.SelectedStatus = status;
        var appointments = IsAdmin
            ? await _appointmentService.GetAllAppointmentsAsync(status)
            : await _appointmentService.GetVetAppointmentsAsync(UserId, status);
        return View(appointments);
    }

    // GET: Appointment/Details/5
    public async Task<IActionResult> Details(int id)
    {
        // The service checks ownership/authorization; returns null for an unauthorized or missing record.
        var appointment = await _appointmentService.GetAsync(id, UserId, IsAdmin);
        if (appointment == null) return NotFound();
        return View(appointment);
    }

    // GET: Appointment/Create
    [Authorize(Roles = Roles.Member)]
    public async Task<IActionResult> Create(int? petId)
    {
        var model = new CreateAppointmentViewModel();
        if (petId != null && await MyPets().AnyAsync(p => p.Id == petId))
            model.PetId = petId;

        await PopulateListsAsync(model);
        return View(model);
    }

    // POST: Appointment/Create
    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = Roles.Member)]
    public async Task<IActionResult> Create(CreateAppointmentViewModel model)
    {
        DateTime start = default;
        if (ModelState.IsValid)
        {
            if (!TimeSpan.TryParseExact(model.Time, "hh\\:mm", CultureInfo.InvariantCulture, out var time))
                ModelState.AddModelError(nameof(model.Time), "Invalid time.");
            else
                start = model.Date!.Value.ToDateTime(TimeOnly.MinValue) + time;
        }

        if (ModelState.IsValid && start <= DateTime.Now)
            ModelState.AddModelError(nameof(model.Date), "Cannot book an appointment in the past.");

        if (ModelState.IsValid)
        {
            var result = await _appointmentService.CreateAsync(UserId, model.PetId!.Value,
                model.ServiceId!.Value, model.VetId!.Value, start, model.MemberNote);

            if (result.Success)
            {
                TempData["Success"] = "Your appointment request has been received and is pending approval.";
                return RedirectToAction(nameof(Details), new { id = result.Appointment!.Id });
            }

            ModelState.AddModelError(string.Empty, result.Error ?? "Could not create the appointment.");
        }

        await PopulateListsAsync(model);
        return View(model);
    }

    // GET: Appointment/GetAvailableVets?serviceId=1  (JSON for the dependent dropdown on the form)
    [Authorize(Roles = Roles.Member)]
    public async Task<IActionResult> GetAvailableVets(int serviceId)
    {
        var vets = await _context.Vets.AsNoTracking()
            .Where(v => v.IsActive && v.Services.Any(s => s.Id == serviceId))
            .OrderBy(v => v.FirstName).ThenBy(v => v.LastName)
            .Select(v => new { id = v.Id, name = (v.Title + " " + v.FirstName + " " + v.LastName).Trim() })
            .ToListAsync();
        return Json(vets);
    }

    // GET: Appointment/GetAvailableSlots?vetId=1&serviceId=1&date=2026-12-20
    [Authorize(Roles = Roles.Member)]
    public async Task<IActionResult> GetAvailableSlots(int vetId, int serviceId, DateOnly date)
    {
        if (date < DateOnly.FromDateTime(DateTime.Today))
            return Json(Array.Empty<string>());

        var slots = await _appointmentService.GetAvailableSlotsAsync(vetId, serviceId, date);
        return Json(slots.Where(s => s > DateTime.Now).Select(s => s.ToString("HH:mm")));
    }

    // POST: Appointment/Cancel/5  (a member cancels their own appointment)
    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = Roles.Member)]
    public async Task<IActionResult> Cancel(int id)
    {
        var result = await _appointmentService.CancelAsync(id, UserId);
        Notify(result, "Appointment has been cancelled.");
        return RedirectToAction(nameof(Details), new { id });
    }

    // POST: Appointment/Approve/5
    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = $"{Roles.Admin},{Roles.Vet}")]
    public async Task<IActionResult> Approve(int id)
    {
        var result = await _appointmentService.ApproveAsync(id, UserId, IsAdmin);
        Notify(result, "Appointment has been approved.");
        return RedirectToAction(nameof(Manage));
    }

    // POST: Appointment/Reject/5
    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = $"{Roles.Admin},{Roles.Vet}")]
    public async Task<IActionResult> Reject(int id, string? rejectionReason)
    {
        var result = await _appointmentService.RejectAsync(id, UserId, IsAdmin, rejectionReason);
        Notify(result, "Appointment has been rejected.");
        return RedirectToAction(nameof(Manage));
    }

    // POST: Appointment/Complete/5
    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = $"{Roles.Admin},{Roles.Vet}")]
    public async Task<IActionResult> Complete(int id)
    {
        var result = await _appointmentService.CompleteAsync(id, UserId, IsAdmin);
        Notify(result, "Appointment has been marked as completed.");
        return RedirectToAction(nameof(Manage));
    }

    private IQueryable<Pet> MyPets()
    {
        var userId = UserId;
        return _context.Pets.Where(p => p.OwnerId == userId);
    }

    private void Notify(AppointmentResult result, string successMessage)
    {
        if (result.Success) TempData["Success"] = successMessage;
        else TempData["Error"] = result.Error ?? "The operation could not be completed.";
    }

    /// <summary>Form lists: only the member's own pets and active services.</summary>
    private async Task PopulateListsAsync(CreateAppointmentViewModel model)
    {
        var pets = await MyPets().AsNoTracking().OrderBy(p => p.Name).ToListAsync();
        ViewBag.Pets = new SelectList(pets, nameof(Pet.Id), nameof(Pet.Name), model.PetId);

        var services = await _context.Services.AsNoTracking()
            .Where(s => s.IsActive).OrderBy(s => s.Name)
            .Select(s => new { s.Id, Label = s.Name + " (" + s.DurationMinutes + " min, " + s.Price + ")" })
            .ToListAsync();
        ViewBag.Services = new SelectList(services, "Id", "Label", model.ServiceId);

        if (model.ServiceId != null)
        {
            var serviceId = model.ServiceId;
            var vets = await _context.Vets.AsNoTracking()
                .Where(v => v.IsActive && v.Services.Any(s => s.Id == serviceId))
                .OrderBy(v => v.FirstName)
                .ToListAsync();
            ViewBag.Vets = new SelectList(vets, nameof(Vet.Id), nameof(Vet.FullName), model.VetId);
        }
        else
        {
            ViewBag.Vets = new SelectList(Array.Empty<Vet>(), nameof(Vet.Id), nameof(Vet.FullName));
        }
    }
}
