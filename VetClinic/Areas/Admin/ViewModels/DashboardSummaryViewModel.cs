namespace VetClinic.Areas.Admin.ViewModels;

/// <summary>Summary counters shown on the Admin panel's home page.</summary>
public class DashboardSummaryViewModel
{
    public int ServiceCount { get; set; }
    public int VetCount { get; set; }
    public int PendingAppointmentCount { get; set; }
    public int TodayAppointmentCount { get; set; }
}
