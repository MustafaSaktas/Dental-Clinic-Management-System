namespace DentaCare.Models;

/// <summary>
/// Maps to the SQLite Appointments table.
/// </summary>
public class Appointment
{
    public int Id { get; set; }
    public int PatientId { get; set; }
    public int SlotId { get; set; }
    public string Reason { get; set; } = string.Empty;
    public AppointmentStatus Status { get; set; } = AppointmentStatus.Pending;
    public DateTime CreatedAt { get; set; } = DateTime.Now;

    // Convenience joined fields populated by service layer for UI display
    public string PatientName { get; set; } = string.Empty;
    public string PatientPhone { get; set; } = string.Empty;
    public int DentistId { get; set; }
    public string DentistName { get; set; } = string.Empty;
    public string DentistSpecialty { get; set; } = string.Empty;
    public string Room { get; set; } = string.Empty;
    public DateTime SlotStart { get; set; }
    public DateTime SlotEnd { get; set; }
    public bool HasTreatment { get; set; }

    public string TimeDisplay => $"{SlotStart:dd MMM yyyy}  {SlotStart:HH:mm}-{SlotEnd:HH:mm}";
}
