using DentaCare.Models;

namespace DentaCare.Services.Mock;

/// <summary>
/// In-memory seed data so the entire WinForms UI can be tested and demonstrated
/// before the SQLite backend is plugged in.
/// </summary>
public class MockDataStore
{
    private int _nextUserId = 1;
    private int _nextSlotId = 1;
    private int _nextAppointmentId = 1;
    private int _nextTreatmentId = 1;

    public List<User> Users { get; } = [];
    public List<DentistProfile> DentistProfiles { get; } = [];
    public List<Availability> Availabilities { get; } = [];
    public List<Appointment> Appointments { get; } = [];
    public List<Treatment> Treatments { get; } = [];

    public int NextUserId() => _nextUserId++;
    public int NextSlotId() => _nextSlotId++;
    public int NextAppointmentId() => _nextAppointmentId++;
    public int NextTreatmentId() => _nextTreatmentId++;

    public MockDataStore()
    {
        Seed();
    }

    private void Seed()
    {
        // Dentists (Password for demo accounts: "1234")
        var drAyse = AddUser("dr.ayse", "1234", "Dr. Ayse Yilmaz", "ayse@dentacare.com", "0555 100 1010", UserRole.Dentist);
        var drMehmet = AddUser("dr.mehmet", "1234", "Dr. Mehmet Kaya", "mehmet@dentacare.com", "0555 200 2020", UserRole.Dentist);

        DentistProfiles.Add(new DentistProfile { UserId = drAyse.Id, Specialty = "General Dentistry", Room = "101", FullName = drAyse.FullName, Email = drAyse.Email, Phone = drAyse.Phone });
        DentistProfiles.Add(new DentistProfile { UserId = drMehmet.Id, Specialty = "Orthodontics", Room = "202", FullName = drMehmet.FullName, Email = drMehmet.Email, Phone = drMehmet.Phone });

        // Patients (Password for demo accounts: "1234")
        var patAli = AddUser("patient", "1234", "Ali Demir", "ali.demir@email.com", "0532 411 2233", UserRole.Patient);
        var patZeynep = AddUser("zeynep", "1234", "Zeynep Sahin", "zeynep@email.com", "0533 522 3344", UserRole.Patient);
        var patCan = AddUser("can", "1234", "Can Ozturk", "can@email.com", "0534 633 4455", UserRole.Patient);

        var today = DateTime.Today;

        // Past slots for completed treatments / chart stats
        var pSlot1 = AddSlot(drAyse.Id, today.AddDays(-6).AddHours(10), today.AddDays(-6).AddHours(11));
        var pSlot2 = AddSlot(drAyse.Id, today.AddDays(-4).AddHours(14), today.AddDays(-4).AddHours(15));
        var pSlot3 = AddSlot(drAyse.Id, today.AddDays(-2).AddHours(11), today.AddDays(-2).AddHours(12));
        var pSlot4 = AddSlot(drMehmet.Id, today.AddDays(-3).AddHours(9), today.AddDays(-3).AddHours(10));

        // Today's slots
        var tSlot1 = AddSlot(drAyse.Id, today.AddHours(9), today.AddHours(10));
        var tSlot2 = AddSlot(drAyse.Id, today.AddHours(10), today.AddHours(11));
        var tSlot3 = AddSlot(drAyse.Id, today.AddHours(13), today.AddHours(14));
        var tSlot4 = AddSlot(drAyse.Id, today.AddHours(15), today.AddHours(16));

        // Upcoming slots (next 5 days) for both dentists
        var futureSlotsAyse = new List<Availability>();
        for (int d = 1; d <= 5; d++)
        {
            var day = today.AddDays(d);
            futureSlotsAyse.Add(AddSlot(drAyse.Id, day.AddHours(9), day.AddHours(10)));
            futureSlotsAyse.Add(AddSlot(drAyse.Id, day.AddHours(11), day.AddHours(12)));
            futureSlotsAyse.Add(AddSlot(drAyse.Id, day.AddHours(14), day.AddHours(15)));
            futureSlotsAyse.Add(AddSlot(drAyse.Id, day.AddHours(16), day.AddHours(17)));

            AddSlot(drMehmet.Id, day.AddHours(10), day.AddHours(11));
            AddSlot(drMehmet.Id, day.AddHours(13), day.AddHours(14));
            AddSlot(drMehmet.Id, day.AddHours(15), day.AddHours(16));
        }

        // Seed past completed appointments + treatments
        var a1 = AddAppointment(patAli.Id, pSlot1.Id, "Routine check-up and scaling", AppointmentStatus.Completed, today.AddDays(-8));
        var a2 = AddAppointment(patZeynep.Id, pSlot2.Id, "Molar tooth pain", AppointmentStatus.Completed, today.AddDays(-6));
        var a3 = AddAppointment(patAli.Id, pSlot3.Id, "Composite filling follow-up", AppointmentStatus.Completed, today.AddDays(-4));
        var a4 = AddAppointment(patCan.Id, pSlot4.Id, "Braces consultation", AppointmentStatus.Completed, today.AddDays(-5));

        AddTreatment(a1.Id, "Scaling & Polishing", "All", "Mild plaque removed. Recommended brushing twice daily.", today.AddDays(-6).AddHours(11));
        AddTreatment(a2.Id, "Root Canal Therapy", "#36", "First session completed. Prescribed mild painkiller.", today.AddDays(-4).AddHours(15));
        AddTreatment(a3.Id, "Composite Filling", "#14", "Small cavity filled cleanly with shade A2 composite.", today.AddDays(-2).AddHours(12));
        AddTreatment(a4.Id, "Orthodontic Evaluation", "Upper/Lower", "Initial dental impressions taken for aligner plan.", today.AddDays(-3).AddHours(10));

        // Seed today's appointments
        AddAppointment(patZeynep.Id, tSlot1.Id, "Follow-up after root canal", AppointmentStatus.Completed, today.AddDays(-2));
        AddAppointment(patAli.Id, tSlot2.Id, "Upper tooth sensitivity", AppointmentStatus.Confirmed, today.AddDays(-1));
        AddAppointment(patCan.Id, tSlot3.Id, "Wisdom tooth check", AppointmentStatus.Pending, today.AddHours(-3));

        // Seed upcoming appointments
        AddAppointment(patAli.Id, futureSlotsAyse[1].Id, "Teeth whitening consultation", AppointmentStatus.Pending, today.AddHours(-2));
        AddAppointment(patZeynep.Id, futureSlotsAyse[4].Id, "Annual check-up", AppointmentStatus.Confirmed, today.AddDays(-1));
        AddAppointment(patCan.Id, futureSlotsAyse[6].Id, "Cleaning", AppointmentStatus.Rejected, today.AddDays(-2));
    }

    private User AddUser(string username, string password, string fullName, string email, string phone, UserRole role)
    {
        var user = new User
        {
            Id = NextUserId(),
            Username = username,
            PasswordHash = $"mock:{password}",
            FullName = fullName,
            Email = email,
            Phone = phone,
            Role = role,
            IsActive = true
        };
        Users.Add(user);
        return user;
    }

    private Availability AddSlot(int dentistId, DateTime start, DateTime end)
    {
        var slot = new Availability
        {
            Id = NextSlotId(),
            DentistId = dentistId,
            SlotStart = start,
            SlotEnd = end
        };
        Availabilities.Add(slot);
        return slot;
    }

    private Appointment AddAppointment(int patientId, int slotId, string reason, AppointmentStatus status, DateTime createdAt)
    {
        var appt = new Appointment
        {
            Id = NextAppointmentId(),
            PatientId = patientId,
            SlotId = slotId,
            Reason = reason,
            Status = status,
            CreatedAt = createdAt
        };
        Appointments.Add(appt);
        return appt;
    }

    private void AddTreatment(int appointmentId, string procedure, string tooth, string notes, DateTime createdAt)
    {
        Treatments.Add(new Treatment
        {
            Id = NextTreatmentId(),
            AppointmentId = appointmentId,
            ProcedureName = procedure,
            ToothNumber = tooth,
            Notes = notes,
            CreatedAt = createdAt
        });
    }

    public bool IsSlotActivelyBooked(int slotId, int? excludeAppointmentId = null) =>
        Appointments.Any(a =>
            a.SlotId == slotId &&
            a.Id != excludeAppointmentId &&
            a.Status is AppointmentStatus.Pending or AppointmentStatus.Confirmed or AppointmentStatus.Completed);

    public Appointment HydrateAppointment(Appointment a)
    {
        var patient = Users.FirstOrDefault(u => u.Id == a.PatientId);
        var slot = Availabilities.FirstOrDefault(s => s.Id == a.SlotId);
        var dentist = slot != null ? Users.FirstOrDefault(u => u.Id == slot.DentistId) : null;
        var profile = slot != null ? DentistProfiles.FirstOrDefault(p => p.UserId == slot.DentistId) : null;

        return new Appointment
        {
            Id = a.Id,
            PatientId = a.PatientId,
            SlotId = a.SlotId,
            Reason = a.Reason,
            Status = a.Status,
            CreatedAt = a.CreatedAt,
            PatientName = patient?.FullName ?? "Unknown",
            PatientPhone = patient?.Phone ?? "",
            DentistId = slot?.DentistId ?? 0,
            DentistName = dentist?.FullName ?? "Unknown",
            DentistSpecialty = profile?.Specialty ?? "",
            Room = profile?.Room ?? "",
            SlotStart = slot?.SlotStart ?? DateTime.MinValue,
            SlotEnd = slot?.SlotEnd ?? DateTime.MinValue,
            HasTreatment = Treatments.Any(t => t.AppointmentId == a.Id)
        };
    }

    public Treatment HydrateTreatment(Treatment t)
    {
        var appt = Appointments.FirstOrDefault(a => a.Id == t.AppointmentId);
        var slot = appt != null ? Availabilities.FirstOrDefault(s => s.Id == appt.SlotId) : null;
        var patient = appt != null ? Users.FirstOrDefault(u => u.Id == appt.PatientId) : null;
        var dentist = slot != null ? Users.FirstOrDefault(u => u.Id == slot.DentistId) : null;

        return new Treatment
        {
            Id = t.Id,
            AppointmentId = t.AppointmentId,
            ProcedureName = t.ProcedureName,
            ToothNumber = t.ToothNumber,
            Notes = t.Notes,
            CreatedAt = t.CreatedAt,
            PatientName = patient?.FullName ?? "Unknown",
            DentistName = dentist?.FullName ?? "Unknown",
            AppointmentDate = slot?.SlotStart ?? t.CreatedAt
        };
    }
}
