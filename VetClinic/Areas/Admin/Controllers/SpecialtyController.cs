using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VetClinic.Data;
using VetClinic.Models;

namespace VetClinic.Areas.Admin.Controllers;

/// <summary>Admin CRUD for vet Specialties, independent of the Vet form's selection list.</summary>
[Area("Admin")]
[Authorize(Roles = Roles.Admin)]
public class SpecialtyController : Controller
{
    private readonly ApplicationDbContext _context;

    public SpecialtyController(ApplicationDbContext context)
    {
        _context = context;
    }

    // GET: Admin/Specialty
    public async Task<IActionResult> Index()
    {
        var specialties = await _context.Specialties
            .AsNoTracking()
            .Include(s => s.Vets)
            .OrderBy(s => s.Name)
            .ToListAsync();
        return View(specialties);
    }

    // GET: Admin/Specialty/Create
    public IActionResult Create() => View(new Specialty());

    // POST: Admin/Specialty/Create
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Create([Bind("Name,Description")] Specialty specialty)
    {
        await EnsureUniqueNameAsync(specialty);

        if (!ModelState.IsValid)
            return View(specialty);

        _context.Specialties.Add(specialty);
        await _context.SaveChangesAsync();
        TempData["Success"] = $"Specialty '{specialty.Name}' has been added.";
        return RedirectToAction(nameof(Index));
    }

    // GET: Admin/Specialty/Edit/5
    public async Task<IActionResult> Edit(int id)
    {
        var specialty = await _context.Specialties.AsNoTracking().FirstOrDefaultAsync(s => s.Id == id);
        if (specialty == null) return NotFound();
        return View(specialty);
    }

    // POST: Admin/Specialty/Edit/5
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, [Bind("Id,Name,Description")] Specialty form)
    {
        if (id != form.Id) return NotFound();

        var specialty = await _context.Specialties.FirstOrDefaultAsync(s => s.Id == id);
        if (specialty == null) return NotFound();

        await EnsureUniqueNameAsync(form);

        if (!ModelState.IsValid)
            return View(form);

        specialty.Name = form.Name;
        specialty.Description = form.Description;

        await _context.SaveChangesAsync();
        TempData["Success"] = $"Specialty '{specialty.Name}' has been updated.";
        return RedirectToAction(nameof(Index));
    }

    // GET: Admin/Specialty/Delete/5
    public async Task<IActionResult> Delete(int id)
    {
        var specialty = await _context.Specialties.AsNoTracking()
            .Include(s => s.Vets)
            .FirstOrDefaultAsync(s => s.Id == id);
        if (specialty == null) return NotFound();
        return View(specialty);
    }

    // POST: Admin/Specialty/Delete/5
    [HttpPost, ActionName("Delete"), ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var specialty = await _context.Specialties.Include(s => s.Vets).FirstOrDefaultAsync(s => s.Id == id);
        if (specialty == null) return NotFound();

        if (specialty.Vets.Count > 0)
        {
            TempData["Error"] = $"'{specialty.Name}' cannot be deleted because it is assigned to one or more vets.";
            return RedirectToAction(nameof(Index));
        }

        _context.Specialties.Remove(specialty);
        await _context.SaveChangesAsync();
        TempData["Success"] = $"Specialty '{specialty.Name}' has been deleted.";
        return RedirectToAction(nameof(Index));
    }

    private async Task EnsureUniqueNameAsync(Specialty specialty)
    {
        var name = specialty.Name?.Trim();
        if (string.IsNullOrEmpty(name)) return;

        specialty.Name = name;
        if (await _context.Specialties.AnyAsync(s => s.Name == name && s.Id != specialty.Id))
            ModelState.AddModelError(nameof(Specialty.Name), "A specialty with this name already exists.");
    }
}
