using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using VetClinic.Data;
using VetClinic.Models;

namespace VetClinic.Controllers;

/// <summary>
/// The controller a member uses to manage vaccination records for their own pets
/// (the vaccination schedule). Every query is filtered by the signed-in user's Id;
/// changing the id in the URL cannot expose or modify someone else's vaccination record.
/// </summary>
[Authorize(Roles = Roles.Member)]
public class VaccinationController : Controller
{
    private readonly ApplicationDbContext _context;

    public VaccinationController(ApplicationDbContext context)
    {
        _context = context;
    }

    private string UserId => User.FindFirstValue(ClaimTypes.NameIdentifier) ?? string.Empty;

    private IQueryable<Pet> MyPets()
    {
        var userId = UserId;
        return _context.Pets.Where(p => p.OwnerId == userId);
    }

    private IQueryable<Vaccination> MyVaccinations()
    {
        var userId = UserId;
        return _context.Vaccinations.Where(v => v.Pet!.OwnerId == userId);
    }

    private async Task PopulatePetsAsync(int? selectedId = null)
    {
        var pets = await MyPets().AsNoTracking().OrderBy(p => p.Name).ToListAsync();
        ViewBag.Pets = new SelectList(pets, nameof(Pet.Id), nameof(Pet.Name), selectedId);
    }

    // GET: Vaccination?petId=3
    public async Task<IActionResult> Index(int? petId)
    {
        IQueryable<Vaccination> query = MyVaccinations().Include(v => v.Pet).AsNoTracking();
        if (petId != null)
            query = query.Where(v => v.PetId == petId);

        var vaccinations = await query.OrderByDescending(v => v.DateGiven).ToListAsync();
        await PopulatePetsAsync(petId);
        ViewBag.SelectedPetId = petId;
        return View(vaccinations);
    }

    // GET: Vaccination/Create?petId=3
    public async Task<IActionResult> Create(int? petId)
    {
        var vaccination = new Vaccination { DateGiven = DateOnly.FromDateTime(DateTime.Today) };
        if (petId != null && await MyPets().AnyAsync(p => p.Id == petId))
            vaccination.PetId = petId.Value;

        await PopulatePetsAsync(petId);
        return View(vaccination);
    }

    // POST: Vaccination/Create
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(
        [Bind("PetId,VaccineName,DateGiven,NextDoseDate,Notes")] Vaccination vaccination)
    {
        // A vaccination can only be added for the member's own pet.
        if (!await MyPets().AnyAsync(p => p.Id == vaccination.PetId))
            ModelState.AddModelError(nameof(Vaccination.PetId), "The selected pet does not belong to you.");

        if (!ModelState.IsValid)
        {
            await PopulatePetsAsync(vaccination.PetId);
            return View(vaccination);
        }

        _context.Vaccinations.Add(vaccination);
        await _context.SaveChangesAsync();
        TempData["Success"] = $"Vaccination record for {vaccination.VaccineName} has been added.";
        return RedirectToAction(nameof(Index), new { petId = vaccination.PetId });
    }

    // GET: Vaccination/Edit/5
    public async Task<IActionResult> Edit(int id)
    {
        var vaccination = await MyVaccinations().Include(v => v.Pet).AsNoTracking().FirstOrDefaultAsync(v => v.Id == id);
        if (vaccination == null) return NotFound();
        return View(vaccination);
    }

    // POST: Vaccination/Edit/5
    [HttpPost, ActionName(nameof(Edit)), ValidateAntiForgeryToken]
    public async Task<IActionResult> EditPost(int id)
    {
        var vaccination = await MyVaccinations().Include(v => v.Pet).FirstOrDefaultAsync(v => v.Id == id);
        if (vaccination == null) return NotFound();

        // The pet cannot be changed; only the permitted fields are updated.
        var updated = await TryUpdateModelAsync(vaccination, string.Empty,
            v => v.VaccineName, v => v.DateGiven, v => v.NextDoseDate, v => v.Notes);
        if (!updated || !ModelState.IsValid) return View(vaccination);

        await _context.SaveChangesAsync();
        TempData["Success"] = $"Vaccination record for {vaccination.VaccineName} has been updated.";
        return RedirectToAction(nameof(Index), new { petId = vaccination.PetId });
    }

    // GET: Vaccination/Delete/5
    public async Task<IActionResult> Delete(int id)
    {
        var vaccination = await MyVaccinations().Include(v => v.Pet).AsNoTracking().FirstOrDefaultAsync(v => v.Id == id);
        if (vaccination == null) return NotFound();
        return View(vaccination);
    }

    // POST: Vaccination/Delete/5
    [HttpPost, ActionName(nameof(Delete)), ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var vaccination = await MyVaccinations().FirstOrDefaultAsync(v => v.Id == id);
        if (vaccination == null) return NotFound();

        var petId = vaccination.PetId;
        _context.Vaccinations.Remove(vaccination);
        await _context.SaveChangesAsync();
        TempData["Success"] = "Vaccination record has been deleted.";
        return RedirectToAction(nameof(Index), new { petId });
    }
}
