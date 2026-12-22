namespace DentaCare.Models;

public enum UserRole
{
    Patient,
    Dentist
}

public enum AppointmentStatus
{
    Pending,
    Confirmed,
    Rejected,
    Cancelled,
    Completed
}
