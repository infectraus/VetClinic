using VetClinic.Models;

namespace VetClinic.Extensions;

public static class AppointmentStatusExtensions
{
    /// <summary>CSS class for a colored status badge, matching the palette in site.css.</summary>
    public static string BadgeClass(this AppointmentStatus status) => status switch
    {
        AppointmentStatus.Pending => "badge badge-status-pending",
        AppointmentStatus.Approved => "badge badge-status-approved",
        AppointmentStatus.Rejected => "badge badge-status-rejected",
        AppointmentStatus.Completed => "badge badge-status-completed",
        AppointmentStatus.Cancelled => "badge badge-status-cancelled",
        _ => "badge text-bg-secondary"
    };
}
