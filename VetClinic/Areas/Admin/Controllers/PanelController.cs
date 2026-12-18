using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VetClinic.Areas.Admin.ViewModels;
using VetClinic.Data;
using VetClinic.Models;

namespace VetClinic.Areas.Admin.Controllers;

/// <summary>Admin panel home page: clinic summary counters.</summary>
[Area("Admin")]
[Authorize(Roles = Roles.Admin)]
public class PanelController : Controller
{
    private readonly ApplicationDbContext _context;

    public PanelController(ApplicationDbContext context)
    {
        _context = context;
    }

    // GET: Admin/Panel
    public async Task<IActionResult> Index()
    {
        var today = DateTime.Today;

        var model = new DashboardSummaryViewModel
        {
            ServiceCount = await _context.Services.CountAsync(),
            VetCount = await _context.Vets.CountAsync(),
            PendingAppointmentCount = await _context.Appointments
                .CountAsync(a => a.Status == AppointmentStatus.Pending),
            TodayAppointmentCount = await _context.Appointments
                .CountAsync(a => a.StartTime >= today
                              && a.StartTime < today.AddDays(1)
                              && a.Status == AppointmentStatus.Approved)
        };

        return View(model);
    }
}
