namespace DentaCare.Models;

/// <summary>
/// Maps to the SQLite DentistProfiles table (1 -> 0..1 with Users).
/// </summary>
public class DentistProfile
{
    public int UserId { get; set; }
    public string Specialty { get; set; } = string.Empty;
    public string Room { get; set; } = string.Empty;

    // Convenience display fields populated by join/service layer
    public string FullName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string Phone { get; set; } = string.Empty;

    public override string ToString() => $"{FullName} ({Specialty} - Room {Room})";
}
