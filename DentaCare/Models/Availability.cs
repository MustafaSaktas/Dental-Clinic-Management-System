namespace DentaCare.Models;

/// <summary>
/// Maps to the SQLite Availability table (dentist working time slots).
/// </summary>
public class Availability
{
    public int Id { get; set; }
    public int DentistId { get; set; }
    public DateTime SlotStart { get; set; }
    public DateTime SlotEnd { get; set; }

    // Convenience fields populated by service layer
    public string DentistName { get; set; } = string.Empty;
    public bool IsBooked { get; set; }

    public string TimeRangeDisplay => $"{SlotStart:HH:mm} - {SlotEnd:HH:mm}";
    public string FullDisplay => $"{SlotStart:dd MMM yyyy, HH:mm} - {SlotEnd:HH:mm}";

    public override string ToString() => TimeRangeDisplay;
}
