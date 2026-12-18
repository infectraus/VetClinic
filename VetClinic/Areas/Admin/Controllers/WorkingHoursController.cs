using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VetClinic.Data;

namespace VetClinic.Areas.Admin.Controllers;

/// <summary>Admin screen for editing the clinic's weekly working hours (one row per day).</summary>
[Area("Admin")]
[Authorize(Roles = Roles.Admin)]
public class WorkingHoursController : Controller
{
    private readonly ApplicationDbContext _context;

    public WorkingHoursController(ApplicationDbContext context)
    {
        _context = context;
    }

    // GET: Admin/WorkingHours
    public async Task<IActionResult> Index()
    {
        var hours = await _context.WorkingHours.AsNoTracking().ToListAsync();
        var ordered = hours.OrderBy(h => h.Day == DayOfWeek.Sunday ? 7 : (int)h.Day).ToList();
        return View(ordered);
    }

    // POST: Admin/WorkingHours/Update
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Update(int id, TimeOnly openTime, TimeOnly closeTime, bool isClosed)
    {
        var record = await _context.WorkingHours.FirstOrDefaultAsync(w => w.Id == id);
        if (record == null) return NotFound();

        if (!isClosed && closeTime <= openTime)
        {
            TempData["Error"] = $"Closing time must be after opening time ({record.Day}).";
            return RedirectToAction(nameof(Index));
        }

        record.OpenTime = openTime;
        record.CloseTime = closeTime;
        record.IsClosed = isClosed;
        await _context.SaveChangesAsync();

        TempData["Success"] = $"Working hours for {record.Day} have been updated.";
        return RedirectToAction(nameof(Index));
    }
}
