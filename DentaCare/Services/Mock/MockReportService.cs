using DentaCare.Models;
using DentaCare.Services.Interfaces;

namespace DentaCare.Services.Mock;

public class MockReportService(IAppointmentService appointments, ITreatmentService treatments) : IReportService
{
    public PatientDashboardSummary GetPatientDashboardSummary(int patientId)
    {
        var appts = appointments.GetPatientAppointments(patientId);
        var upcoming = appts
            .Where(a => a.SlotStart >= DateTime.Now && a.Status is AppointmentStatus.Pending or AppointmentStatus.Confirmed)
            .OrderBy(a => a.SlotStart)
            .ToList();

        return new PatientDashboardSummary(
            UpcomingCount: upcoming.Count,
            PendingCount: appts.Count(a => a.Status == AppointmentStatus.Pending),
            CompletedCount: appts.Count(a => a.Status == AppointmentStatus.Completed),
            TotalTreatments: treatments.GetPatientTreatments(patientId).Count,
            NextAppointment: upcoming.FirstOrDefault()
        );
    }

    public DentistDashboardSummary GetDentistDashboardSummary(int dentistId)
    {
        var appts = appointments.GetDentistAppointments(dentistId);
        var today = DateTime.Today;
        return new DentistDashboardSummary(
            TodayAppointments: appts.Count(a => a.SlotStart.Date == today),
            TotalPatients: appts.Select(a => a.PatientId).Distinct().Count(),
            PendingRequests: appts.Count(a => a.Status == AppointmentStatus.Pending),
            CompletedToday: appts.Count(a => a.SlotStart.Date == today && a.Status == AppointmentStatus.Completed)
        );
    }

    public IReadOnlyList<ChartDataPoint> GetWeeklyAppointmentStats(int dentistId)
    {
        var appts = appointments.GetDentistAppointments(dentistId);
        var startDay = DateTime.Today.AddDays(-6);
        var result = new List<ChartDataPoint>();
        for (int i = 0; i < 7; i++)
        {
            var day = startDay.AddDays(i);
            result.Add(new ChartDataPoint(day.ToString("ddd"), appts.Count(a => a.SlotStart.Date == day)));
        }
        return result;
    }

    public IReadOnlyList<ChartDataPoint> GetStatusBreakdown(int dentistId)
    {
        var appts = appointments.GetDentistAppointments(dentistId);
        return Enum.GetValues<AppointmentStatus>()
            .Select(status => new ChartDataPoint(status.ToString(), appts.Count(a => a.Status == status)))
            .ToList();
    }

    public IReadOnlyList<ChartDataPoint> GetTreatmentBreakdown(int dentistId) =>
        treatments.GetDentistTreatments(dentistId)
            .GroupBy(t => t.ProcedureName)
            .OrderByDescending(g => g.Count())
            .Select(g => new ChartDataPoint(g.Key, g.Count()))
            .ToList();
}
