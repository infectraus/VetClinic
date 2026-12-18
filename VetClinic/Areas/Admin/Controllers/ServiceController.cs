using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VetClinic.Data;
using VetClinic.Models;

namespace VetClinic.Areas.Admin.Controllers;

/// <summary>Admin CRUD for Services (name, duration, price).</summary>
[Area("Admin")]
[Authorize(Roles = Roles.Admin)]
public class ServiceController : Controller
{
    private readonly ApplicationDbContext _context;

    public ServiceController(ApplicationDbContext context)
    {
        _context = context;
    }

    // GET: Admin/Service
    public async Task<IActionResult> Index()
    {
        var services = await _context.Services
            .AsNoTracking()
            .OrderBy(s => s.Name)
            .ToListAsync();
        return View(services);
    }

    // GET: Admin/Service/Create
    public IActionResult Create() => View(new Service());

    // POST: Admin/Service/Create
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Create([Bind("Name,Description,DurationMinutes,Price,IsActive")] Service service)
    {
        await EnsureUniqueNameAsync(service);

        if (!ModelState.IsValid)
            return View(service);

        _context.Services.Add(service);
        await _context.SaveChangesAsync();
        TempData["Success"] = $"Service '{service.Name}' has been added.";
        return RedirectToAction(nameof(Index));
    }

    // GET: Admin/Service/Edit/5
    public async Task<IActionResult> Edit(int id)
    {
        var service = await _context.Services.AsNoTracking().FirstOrDefaultAsync(s => s.Id == id);
        if (service == null) return NotFound();
        return View(service);
    }

    // POST: Admin/Service/Edit/5
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, [Bind("Id,Name,Description,DurationMinutes,Price,IsActive")] Service form)
    {
        if (id != form.Id) return NotFound();

        var service = await _context.Services.FirstOrDefaultAsync(s => s.Id == id);
        if (service == null) return NotFound();

        await EnsureUniqueNameAsync(form);

        if (!ModelState.IsValid)
            return View(form);

        service.Name = form.Name;
        service.Description = form.Description;
        service.DurationMinutes = form.DurationMinutes;
        service.Price = form.Price;
        service.IsActive = form.IsActive;

        await _context.SaveChangesAsync();
        TempData["Success"] = $"Service '{service.Name}' has been updated.";
        return RedirectToAction(nameof(Index));
    }

    // GET: Admin/Service/Delete/5
    public async Task<IActionResult> Delete(int id)
    {
        var service = await _context.Services.AsNoTracking().FirstOrDefaultAsync(s => s.Id == id);
        if (service == null) return NotFound();

        ViewBag.AppointmentCount = await _context.Appointments.CountAsync(a => a.ServiceId == id);
        return View(service);
    }

    // POST: Admin/Service/Delete/5
    [HttpPost, ActionName("Delete"), ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var service = await _context.Services.FirstOrDefaultAsync(s => s.Id == id);
        if (service == null) return NotFound();

        // Appointment history is preserved: a service with appointments cannot be deleted, only deactivated.
        if (await _context.Appointments.AnyAsync(a => a.ServiceId == id))
        {
            TempData["Error"] = $"'{service.Name}' cannot be deleted because it has appointments on record. " +
                                 "You can deactivate it instead.";
            return RedirectToAction(nameof(Index));
        }

        _context.Services.Remove(service);
        await _context.SaveChangesAsync();
        TempData["Success"] = $"Service '{service.Name}' has been deleted.";
        return RedirectToAction(nameof(Index));
    }

    /// <summary>Service names are unique in the database; reports the clash as a validation error.</summary>
    private async Task EnsureUniqueNameAsync(Service service)
    {
        var name = service.Name?.Trim();
        if (string.IsNullOrEmpty(name)) return;

        service.Name = name;
        if (await _context.Services.AnyAsync(s => s.Name == name && s.Id != service.Id))
            ModelState.AddModelError(nameof(Service.Name), "A service with this name already exists.");
    }
}
