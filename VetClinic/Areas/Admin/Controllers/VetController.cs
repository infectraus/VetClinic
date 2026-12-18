using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using VetClinic.Areas.Admin.ViewModels;
using VetClinic.Data;
using VetClinic.Models;

namespace VetClinic.Areas.Admin.Controllers;

/// <summary>
/// Admin CRUD for Vets. Services and specialties are selected on the form; weekly
/// availability slots are managed from the details page.
/// </summary>
[Area("Admin")]
[Authorize(Roles = Roles.Admin)]
public class VetController : Controller
{
    private readonly ApplicationDbContext _context;
    private readonly UserManager<ApplicationUser> _userManager;

    public VetController(ApplicationDbContext context, UserManager<ApplicationUser> userManager)
    {
        _context = context;
        _userManager = userManager;
    }

    // GET: Admin/Vet
    public async Task<IActionResult> Index()
    {
        var vets = await _context.Vets
            .AsNoTracking()
            .Include(v => v.Specialties)
            .Include(v => v.Services)
            .OrderBy(v => v.FirstName).ThenBy(v => v.LastName)
            .ToListAsync();
        return View(vets);
    }

    // GET: Admin/Vet/Details/5
    public async Task<IActionResult> Details(int id)
    {
        var vet = await _context.Vets
            .AsNoTracking()
            .Include(v => v.Specialties)
            .Include(v => v.Services)
            .Include(v => v.Availabilities)
            .FirstOrDefaultAsync(v => v.Id == id);
        if (vet == null) return NotFound();
        return View(vet);
    }

    // GET: Admin/Vet/Create
    public async Task<IActionResult> Create()
    {
        var model = new VetFormViewModel();
        await PopulateOptionsAsync(model);
        return View(model);
    }

    // POST: Admin/Vet/Create
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(VetFormViewModel model)
    {
        if (!ModelState.IsValid)
        {
            await PopulateOptionsAsync(model);
            return View(model);
        }

        var vet = new Vet();
        await ApplyFormAsync(vet, model);
        _context.Vets.Add(vet);
        await _context.SaveChangesAsync();

        TempData["Success"] = $"{vet.FullName} has been added. You can now set up their availability.";
        return RedirectToAction(nameof(Details), new { id = vet.Id });
    }

    // GET: Admin/Vet/Edit/5
    public async Task<IActionResult> Edit(int id)
    {
        var vet = await _context.Vets
            .AsNoTracking()
            .Include(v => v.Specialties)
            .Include(v => v.Services)
            .FirstOrDefaultAsync(v => v.Id == id);
        if (vet == null) return NotFound();

        var model = new VetFormViewModel
        {
            Id = vet.Id,
            FirstName = vet.FirstName,
            LastName = vet.LastName,
            Title = vet.Title,
            Phone = vet.Phone,
            Email = vet.Email,
            Bio = vet.Bio,
            IsActive = vet.IsActive,
            SelectedServiceIds = vet.Services.Select(s => s.Id).ToList(),
            SelectedSpecialtyIds = vet.Specialties.Select(s => s.Id).ToList()
        };
        await PopulateOptionsAsync(model);
        return View(model);
    }

    // POST: Admin/Vet/Edit/5
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, VetFormViewModel model)
    {
        if (id != model.Id) return NotFound();

        var vet = await _context.Vets
            .Include(v => v.Specialties)
            .Include(v => v.Services)
            .FirstOrDefaultAsync(v => v.Id == id);
        if (vet == null) return NotFound();

        if (!ModelState.IsValid)
        {
            await PopulateOptionsAsync(model);
            return View(model);
        }

        await ApplyFormAsync(vet, model);
        await _context.SaveChangesAsync();

        TempData["Success"] = $"{vet.FullName} has been updated.";
        return RedirectToAction(nameof(Index));
    }

    // GET: Admin/Vet/Delete/5
    public async Task<IActionResult> Delete(int id)
    {
        var vet = await _context.Vets.AsNoTracking().FirstOrDefaultAsync(v => v.Id == id);
        if (vet == null) return NotFound();

        ViewBag.AppointmentCount = await _context.Appointments.CountAsync(a => a.VetId == id);
        return View(vet);
    }

    // POST: Admin/Vet/Delete/5
    [HttpPost, ActionName("Delete"), ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var vet = await _context.Vets.FirstOrDefaultAsync(v => v.Id == id);
        if (vet == null) return NotFound();

        // Appointment history is preserved: a vet with appointments cannot be deleted, only deactivated.
        if (await _context.Appointments.AnyAsync(a => a.VetId == id))
        {
            TempData["Error"] = $"{vet.FullName} cannot be deleted because they have appointments on record. " +
                                 "You can deactivate them instead.";
            return RedirectToAction(nameof(Index));
        }

        _context.Vets.Remove(vet);
        await _context.SaveChangesAsync();
        TempData["Success"] = $"{vet.FullName} has been deleted.";
        return RedirectToAction(nameof(Index));
    }

    // POST: Admin/Vet/CreateAccount
    // Opens a login account in the "Vet" role so the vet can manage their own appointments.
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> CreateAccount(int vetId, string? email, string? password)
    {
        var vet = await _context.Vets.FirstOrDefaultAsync(v => v.Id == vetId);
        if (vet == null) return NotFound();

        IActionResult BackToDetails() => RedirectToAction(nameof(Details), new { id = vetId });

        if (vet.UserId != null)
        {
            TempData["Error"] = "This vet already has a login account.";
            return BackToDetails();
        }

        email = email?.Trim();
        if (string.IsNullOrEmpty(email) || !new EmailAddressAttribute().IsValid(email) || string.IsNullOrEmpty(password))
        {
            TempData["Error"] = "Enter a valid email and password.";
            return BackToDetails();
        }

        // An existing account (e.g. a member's) cannot be linked to a vet.
        if (await _userManager.FindByEmailAsync(email) != null)
        {
            TempData["Error"] = "A user with this email address already exists.";
            return BackToDetails();
        }

        var user = new ApplicationUser
        {
            UserName = email,
            Email = email,
            EmailConfirmed = true,
            FirstName = vet.FirstName,
            LastName = vet.LastName
        };

        var result = await _userManager.CreateAsync(user, password);
        if (!result.Succeeded)
        {
            TempData["Error"] = string.Join(" ", result.Errors.Select(e => e.Description));
            return BackToDetails();
        }

        await _userManager.AddToRoleAsync(user, Roles.Vet);
        vet.UserId = user.Id;
        await _context.SaveChangesAsync();

        TempData["Success"] = $"A login account has been created for {vet.FullName}.";
        return BackToDetails();
    }

    // POST: Admin/Vet/AddAvailability
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> AddAvailability(int vetId, DayOfWeek day, TimeOnly startTime, TimeOnly endTime)
    {
        if (!await _context.Vets.AnyAsync(v => v.Id == vetId)) return NotFound();

        if (endTime <= startTime)
        {
            TempData["Error"] = "End time must be after start time.";
            return RedirectToAction(nameof(Details), new { id = vetId });
        }

        // Does not allow adding an interval that overlaps an existing one on the same day.
        var overlaps = await _context.Availabilities.AnyAsync(a =>
            a.VetId == vetId && a.Day == day &&
            a.StartTime < endTime && startTime < a.EndTime);
        if (overlaps)
        {
            TempData["Error"] = "This time range overlaps another range already defined for the same day.";
            return RedirectToAction(nameof(Details), new { id = vetId });
        }

        _context.Availabilities.Add(new Availability
        {
            VetId = vetId,
            Day = day,
            StartTime = startTime,
            EndTime = endTime
        });
        await _context.SaveChangesAsync();
        TempData["Success"] = "Availability window has been added.";
        return RedirectToAction(nameof(Details), new { id = vetId });
    }

    // POST: Admin/Vet/RemoveAvailability
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> RemoveAvailability(int id)
    {
        var availability = await _context.Availabilities.FirstOrDefaultAsync(a => a.Id == id);
        if (availability == null) return NotFound();

        var vetId = availability.VetId;
        _context.Availabilities.Remove(availability);
        await _context.SaveChangesAsync();
        TempData["Success"] = "Availability window has been removed.";
        return RedirectToAction(nameof(Details), new { id = vetId });
    }

    /// <summary>Populates the services and specialties selection lists on the form.</summary>
    private async Task PopulateOptionsAsync(VetFormViewModel model)
    {
        model.Services = await _context.Services.AsNoTracking()
            .OrderBy(s => s.Name)
            .Select(s => new SelectListItem(s.Name, s.Id.ToString()))
            .ToListAsync();
        model.Specialties = await _context.Specialties.AsNoTracking()
            .OrderBy(s => s.Name)
            .Select(s => new SelectListItem(s.Name, s.Id.ToString()))
            .ToListAsync();
    }

    /// <summary>Applies the form data to the vet record (fields, services, specialties).</summary>
    private async Task ApplyFormAsync(Vet vet, VetFormViewModel model)
    {
        vet.FirstName = model.FirstName.Trim();
        vet.LastName = model.LastName.Trim();
        vet.Title = model.Title?.Trim();
        vet.Phone = model.Phone?.Trim();
        vet.Email = model.Email?.Trim();
        vet.Bio = model.Bio?.Trim();
        vet.IsActive = model.IsActive;

        var services = await _context.Services
            .Where(s => model.SelectedServiceIds.Contains(s.Id))
            .ToListAsync();
        vet.Services.Clear();
        foreach (var s in services) vet.Services.Add(s);

        var specialties = await _context.Specialties
            .Where(s => model.SelectedSpecialtyIds.Contains(s.Id))
            .ToListAsync();
        vet.Specialties.Clear();
        foreach (var s in specialties) vet.Specialties.Add(s);
    }
}
