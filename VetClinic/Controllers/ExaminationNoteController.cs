using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VetClinic.Data;
using VetClinic.Models;
using VetClinic.Services;
using VetClinic.ViewModels;

namespace VetClinic.Controllers;

/// <summary>
/// The controller the Admin or assigned vet uses to write an examination note for a
/// completed appointment. Authorization and business rules live in IAppointmentService.
/// </summary>
[Authorize(Roles = $"{Roles.Admin},{Roles.Vet}")]
public class ExaminationNoteController : Controller
{
    private readonly IAppointmentService _appointmentService;

    public ExaminationNoteController(IAppointmentService appointmentService)
    {
        _appointmentService = appointmentService;
    }

    private string UserId => User.FindFirstValue(ClaimTypes.NameIdentifier) ?? string.Empty;
    private bool IsAdmin => User.IsInRole(Roles.Admin);

    // GET: ExaminationNote/Write?appointmentId=5  (opens for editing if a note already exists)
    public async Task<IActionResult> Write(int appointmentId)
    {
        var appointment = await _appointmentService.GetAsync(appointmentId, UserId, IsAdmin);
        if (appointment == null) return NotFound();

        if (appointment.Status != AppointmentStatus.Completed)
        {
            TempData["Error"] = "An examination note can only be written for a completed appointment.";
            return RedirectToAction("Manage", "Appointment");
        }

        ViewBag.Appointment = appointment;
        var existing = appointment.ExaminationNote;
        return View(new ExaminationNoteFormViewModel
        {
            AppointmentId = appointment.Id,
            Diagnosis = existing?.Diagnosis ?? string.Empty,
            Treatment = existing?.Treatment,
            Prescription = existing?.Prescription,
            MeasuredWeight = existing?.MeasuredWeight
        });
    }

    // POST: ExaminationNote/Write
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Write(ExaminationNoteFormViewModel model)
    {
        var appointment = await _appointmentService.GetAsync(model.AppointmentId, UserId, IsAdmin);
        if (appointment == null) return NotFound();

        if (ModelState.IsValid)
        {
            var result = await _appointmentService.SaveExaminationNoteAsync(model.AppointmentId, UserId, IsAdmin,
                model.Diagnosis, model.Treatment, model.Prescription, model.MeasuredWeight);
            if (result.Success)
            {
                TempData["Success"] = "Examination note has been saved.";
                return RedirectToAction("Details", "Appointment", new { id = model.AppointmentId });
            }
            ModelState.AddModelError(string.Empty, result.Error ?? "Could not save the examination note.");
        }

        ViewBag.Appointment = appointment;
        return View(model);
    }
}
