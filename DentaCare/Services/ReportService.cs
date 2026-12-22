using DentaCare.Helpers;
using DentaCare.Models;
using DentaCare.Services.Interfaces;

namespace DentaCare.Services;

public class ReportService(IAppointmentService appointments, ITreatmentService treatments) : IReportService
{
    private static bool CanView(int id, UserRole role) =>
        SessionManager.CurrentUser is { IsActive: true } user && user.Id == id && user.Role == role;

    public PatientDashboardSummary GetPatientDashboardSummary(int patientId)
    {
        if (!CanView(patientId, UserRole.Patient))
            return new PatientDashboardSummary(0, 0, 0, 0, null);

        var visits = appointments.GetPatientAppointments(patientId);
        var now = DateTime.Now;
        var upcoming = visits
            .Where(a => a.SlotStart >= now && a.Status is AppointmentStatus.Pending or AppointmentStatus.Confirmed)
            .ToList();

        return new PatientDashboardSummary(
            UpcomingCount: upcoming.Count,
            PendingCount: visits.Count(a => a.Status == AppointmentStatus.Pending),
            CompletedCount: visits.Count(a => a.Status == AppointmentStatus.Completed),
            TotalTreatments: visits.Count(a => a.HasTreatment),
            NextAppointment: upcoming.MinBy(a => a.SlotStart));
    }

    public DentistDashboardSummary GetDentistDashboardSummary(int dentistId)
    {
        if (!CanView(dentistId, UserRole.Dentist))
            return new DentistDashboardSummary(0, 0, 0, 0);

        var visits = appointments.GetDentistAppointments(dentistId);
        var today = DateTime.Today;
        return new DentistDashboardSummary(
            TodayAppointments: visits.Count(a => a.SlotStart.Date == today),
            TotalPatients: visits.Select(a => a.PatientId).Distinct().Count(),
            PendingRequests: visits.Count(a => a.Status == AppointmentStatus.Pending),
            CompletedToday: visits.Count(a => a.SlotStart.Date == today && a.Status == AppointmentStatus.Completed));
    }

    public IReadOnlyList<ChartDataPoint> GetWeeklyAppointmentStats(int dentistId)
    {
        if (!CanView(dentistId, UserRole.Dentist))
            return [];

        var visits = appointments.GetDentistAppointments(dentistId);
        var firstDay = DateTime.Today.AddDays(-6);
        var points = new List<ChartDataPoint>();
        for (int i = 0; i < 7; i++)
        {
            var day = firstDay.AddDays(i);
            points.Add(new ChartDataPoint(day.ToString("ddd"), visits.Count(a => a.SlotStart.Date == day)));
        }
        return points;
    }

    public IReadOnlyList<ChartDataPoint> GetStatusBreakdown(int dentistId)
    {
        if (!CanView(dentistId, UserRole.Dentist))
            return [];

        var visits = appointments.GetDentistAppointments(dentistId);
        return Enum.GetValues<AppointmentStatus>()
            .Select(status => new ChartDataPoint(status.ToString(), visits.Count(a => a.Status == status)))
            .ToList();
    }

    public IReadOnlyList<ChartDataPoint> GetTreatmentBreakdown(int dentistId)
    {
        if (!CanView(dentistId, UserRole.Dentist))
            return [];

        return treatments.GetDentistTreatments(dentistId)
            .GroupBy(t => t.ProcedureName)
            .Select(group => new ChartDataPoint(group.Key, group.Count()))
            .OrderByDescending(point => point.Value)
            .ToList();
    }
}
