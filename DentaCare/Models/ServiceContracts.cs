namespace DentaCare.Models;

/// <summary>
/// Standard result wrapper returned by services so the UI can show clean messages without throwing.
/// </summary>
public record ServiceResult(bool Success, string Message)
{
    public static ServiceResult Ok(string message = "Success.") => new(true, message);
    public static ServiceResult Fail(string message) => new(false, message);
}

public record ServiceResult<T>(bool Success, string Message, T? Data)
{
    public static ServiceResult<T> Ok(T data, string message = "Success.") => new(true, message, data);
    public static ServiceResult<T> Fail(string message) => new(false, message, default);
}

public record PatientDashboardSummary(
    int UpcomingCount,
    int PendingCount,
    int CompletedCount,
    int TotalTreatments,
    Appointment? NextAppointment);

public record DentistDashboardSummary(
    int TodayAppointments,
    int TotalPatients,
    int PendingRequests,
    int CompletedToday);

public record ChartDataPoint(string Label, int Value);

public record PatientOverview(
    int PatientId,
    string FullName,
    string Email,
    string Phone,
    int TotalAppointments,
    int CompletedTreatments,
    DateTime? LastVisit);
