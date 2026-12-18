using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VetClinic.Data;
using VetClinic.Models;

namespace VetClinic.Controllers;

/// <summary>
/// The controller a member (pet owner) uses to manage their own pets. Every query is
/// filtered by the signed-in user's Id, so changing the id in the URL can never show
/// or modify another member's pet.
/// </summary>
[Authorize(Roles = Roles.Member)]
public class PetController : Controller
{
    private const long MaxPhotoBytes = 5 * 1024 * 1024;
    private static readonly string[] AllowedPhotoExtensions = { ".jpg", ".jpeg", ".png", ".gif", ".webp" };

    private readonly ApplicationDbContext _context;
    private readonly IWebHostEnvironment _environment;

    public PetController(ApplicationDbContext context, IWebHostEnvironment environment)
    {
        _context = context;
        _environment = environment;
    }

    /// <summary>The signed-in user's Id (Identity NameIdentifier claim).</summary>
    private string UserId => User.FindFirstValue(ClaimTypes.NameIdentifier) ?? string.Empty;

    /// <summary>Base query restricted to the signed-in member's own pets.</summary>
    private IQueryable<Pet> MyPets()
    {
        var userId = UserId;
        return _context.Pets.Where(p => p.OwnerId == userId);
    }

    // GET: Pet
    public async Task<IActionResult> Index()
    {
        var pets = await MyPets()
            .AsNoTracking()
            .OrderBy(p => p.Name)
            .ToListAsync();

        return View(pets);
    }

    // GET: Pet/Details/5
    public async Task<IActionResult> Details(int? id)
    {
        if (id == null) return NotFound();

        var pet = await MyPets()
            .AsNoTracking()
            .Include(p => p.Vaccinations.OrderByDescending(v => v.DateGiven))
            .Include(p => p.Appointments)
                .ThenInclude(a => a.Service)
            .Include(p => p.Appointments)
                .ThenInclude(a => a.Vet)
            .FirstOrDefaultAsync(p => p.Id == id);

        // Someone else's (or a nonexistent) record returns the same result (existence is not leaked).
        if (pet == null) return NotFound();

        return View(pet);
    }

    // GET: Pet/Create
    public IActionResult Create()
    {
        return View();
    }

    // POST: Pet/Create
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(
        [Bind("Name,Species,Breed,Gender,DateOfBirth,Weight,Notes")] Pet pet, IFormFile? photo)
    {
        // Owner is not taken from the form; it's assigned from the signed-in user.
        ModelState.Remove(nameof(Pet.OwnerId));
        pet.OwnerId = UserId;

        if (photo != null && !TryValidatePhoto(photo))
            return View(pet);

        if (!ModelState.IsValid) return View(pet);

        if (photo != null)
            pet.PhotoPath = await SavePhotoAsync(photo);

        _context.Pets.Add(pet);
        await _context.SaveChangesAsync();

        TempData["Success"] = $"{pet.Name} has been added.";
        return RedirectToAction(nameof(Index));
    }

    // GET: Pet/Edit/5
    public async Task<IActionResult> Edit(int? id)
    {
        if (id == null) return NotFound();

        var pet = await MyPets()
            .AsNoTracking()
            .FirstOrDefaultAsync(p => p.Id == id);

        if (pet == null) return NotFound();

        return View(pet);
    }

    // POST: Pet/Edit/5
    [HttpPost, ActionName(nameof(Edit))]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> EditPost(int? id, IFormFile? photo)
    {
        if (id == null) return NotFound();

        // The record is read with the ownership filter first; if the id submitted from
        // the form belongs to someone else, it won't be found and nothing is changed.
        var pet = await MyPets().FirstOrDefaultAsync(p => p.Id == id);
        if (pet == null) return NotFound();

        if (photo != null && !TryValidatePhoto(photo))
            return View(pet);

        // Only the permitted fields are updated (OwnerId cannot be changed).
        var updated = await TryUpdateModelAsync(pet, string.Empty,
            p => p.Name, p => p.Species, p => p.Breed, p => p.Gender,
            p => p.DateOfBirth, p => p.Weight, p => p.Notes);

        if (!updated || !ModelState.IsValid) return View(pet);

        if (photo != null)
            pet.PhotoPath = await SavePhotoAsync(photo);

        await _context.SaveChangesAsync();

        TempData["Success"] = $"{pet.Name} has been updated.";
        return RedirectToAction(nameof(Index));
    }

    // GET: Pet/Delete/5
    public async Task<IActionResult> Delete(int? id)
    {
        if (id == null) return NotFound();

        var pet = await MyPets()
            .AsNoTracking()
            .FirstOrDefaultAsync(p => p.Id == id);

        if (pet == null) return NotFound();

        return View(pet);
    }

    // POST: Pet/Delete/5
    [HttpPost, ActionName(nameof(Delete))]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var pet = await MyPets().FirstOrDefaultAsync(p => p.Id == id);
        if (pet == null) return NotFound();

        // Appointment history is preserved (Restrict in the DbContext): a pet with appointments cannot be deleted.
        var hasAppointments = await _context.Appointments.AnyAsync(a => a.PetId == id);
        if (hasAppointments)
        {
            TempData["Error"] = $"{pet.Name} cannot be deleted because it has appointments on record.";
            return RedirectToAction(nameof(Details), new { id });
        }

        if (!string.IsNullOrEmpty(pet.PhotoPath))
            DeletePhotoFile(pet.PhotoPath);

        // Vaccination records are removed by the Cascade setting in the DbContext.
        _context.Pets.Remove(pet);
        await _context.SaveChangesAsync();

        TempData["Success"] = $"{pet.Name} has been deleted.";
        return RedirectToAction(nameof(Index));
    }

    private bool TryValidatePhoto(IFormFile photo)
    {
        var extension = Path.GetExtension(photo.FileName).ToLowerInvariant();
        if (!AllowedPhotoExtensions.Contains(extension))
        {
            ModelState.AddModelError("Photo", "Photo must be a JPG, PNG, GIF or WEBP image.");
            return false;
        }

        if (photo.Length > MaxPhotoBytes)
        {
            ModelState.AddModelError("Photo", "Photo can be at most 5 MB.");
            return false;
        }

        return true;
    }

    private async Task<string> SavePhotoAsync(IFormFile photo)
    {
        var uploadsFolder = Path.Combine(_environment.WebRootPath, "uploads", "pets");
        Directory.CreateDirectory(uploadsFolder);

        var extension = Path.GetExtension(photo.FileName).ToLowerInvariant();
        var fileName = $"{Guid.NewGuid()}{extension}";
        var filePath = Path.Combine(uploadsFolder, fileName);

        await using (var stream = new FileStream(filePath, FileMode.Create))
            await photo.CopyToAsync(stream);

        return $"/uploads/pets/{fileName}";
    }

    private void DeletePhotoFile(string photoPath)
    {
        var fullPath = Path.Combine(_environment.WebRootPath, photoPath.TrimStart('/').Replace('/', Path.DirectorySeparatorChar));
        if (System.IO.File.Exists(fullPath))
            System.IO.File.Delete(fullPath);
    }
}
