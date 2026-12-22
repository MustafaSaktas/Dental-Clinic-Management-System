using DentaCare.Models;

namespace DentaCare.Services.Interfaces;

public interface IReportService
{
    PatientDashboardSummary GetPatientDashboardSummary(int patientId);
    DentistDashboardSummary GetDentistDashboardSummary(int dentistId);
    IReadOnlyList<ChartDataPoint> GetWeeklyAppointmentStats(int dentistId);
    IReadOnlyList<ChartDataPoint> GetStatusBreakdown(int dentistId);
    IReadOnlyList<ChartDataPoint> GetTreatmentBreakdown(int dentistId);
}
