namespace DentaCare.Models;

/// <summary>
/// Maps to the SQLite Treatments table (at most 1 treatment per appointment).
/// </summary>
public class Treatment
{
    public int Id { get; set; }
    public int AppointmentId { get; set; }
    public string ProcedureName { get; set; } = string.Empty;
    public string ToothNumber { get; set; } = string.Empty;
    public string Notes { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; } = DateTime.Now;

    // Convenience joined fields populated by service layer for UI display
    public string PatientName { get; set; } = string.Empty;
    public string DentistName { get; set; } = string.Empty;
    public DateTime AppointmentDate { get; set; }
}
