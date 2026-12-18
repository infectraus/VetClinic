using System.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VetClinic.Data;
using VetClinic.Models;

namespace VetClinic.Controllers;

public class HomeController : Controller
{
    private readonly ApplicationDbContext _context;

    public HomeController(ApplicationDbContext context)
    {
        _context = context;
    }

    public IActionResult Index()
    {
        return View();
    }

    // Information about the clinic and its working hours
    public async Task<IActionResult> About()
    {
        var hours = await _context.WorkingHours.AsNoTracking().ToListAsync();
        // Sorted Monday through Sunday
        var ordered = hours.OrderBy(h => h.Day == DayOfWeek.Sunday ? 7 : (int)h.Day).ToList();
        return View(ordered);
    }

    // Invoked by UseStatusCodePagesWithReExecute (404, 403, etc.)
    public IActionResult StatusMessage(int code)
    {
        ViewData["Code"] = code;
        ViewData["Message"] = code switch
        {
            404 => "The page you're looking for could not be found.",
            403 => "You do not have permission to access this page.",
            401 => "You must sign in to view this page.",
            _ => "Something went wrong while processing your request."
        };
        return View();
    }

    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error()
    {
        return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
    }
}
