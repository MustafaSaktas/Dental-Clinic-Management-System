using System.Globalization;
using DentaCare.Data;
using DentaCare.Models;
using Microsoft.Data.Sqlite;

namespace DentaCare.Repositories;

public class AppointmentRepository
{
    private readonly Func<SqliteConnection> createConnection;

    public AppointmentRepository() : this(Database.CreateConnection) { }

    public AppointmentRepository(Func<SqliteConnection> createConnection)
    {
        this.createConnection = createConnection;
    }

    public Appointment? GetById(int id, int userId, UserRole role) =>
        ReadAppointments(userId, role, null, id).FirstOrDefault();

    public IReadOnlyList<Appointment> GetForPatient(int patientId, AppointmentStatus? status = null) =>
        ReadAppointments(patientId, UserRole.Patient, status);

    public IReadOnlyList<Appointment> GetForDentist(int dentistId, AppointmentStatus? status = null) =>
        ReadAppointments(dentistId, UserRole.Dentist, status);

    private List<Appointment> ReadAppointments(int userId, UserRole role, AppointmentStatus? status, int? id = null)
    {
        using var connection = createConnection();
        connection.Open();
        return ReadRows(connection, userId, role, status, id);
    }

    private static List<Appointment> ReadRows(SqliteConnection connection, int userId, UserRole role,
        AppointmentStatus? status, int? id, SqliteTransaction? transaction = null)
    {
        using var command = connection.CreateCommand();
        command.Transaction = transaction;
        command.CommandText = """
            SELECT a.Id, a.PatientId, a.SlotId, a.Reason, a.Status, a.CreatedAt,
                   p.FullName, p.Phone, s.DentistId, d.FullName, f.Specialty, f.Room,
                   s.SlotStart, s.SlotEnd, t.Id
            FROM Appointments a
            JOIN Users p ON p.Id = a.PatientId AND p.Role = 'Patient'
            JOIN Availability s ON s.Id = a.SlotId
            JOIN DentistProfiles f ON f.UserId = s.DentistId
            JOIN Users d ON d.Id = f.UserId AND d.Role = 'Dentist'
            LEFT JOIN Treatments t ON t.AppointmentId = a.Id
            WHERE (($role = 'Patient' AND p.Id = $user AND p.IsActive = 1)
                OR ($role = 'Dentist' AND d.Id = $user AND d.IsActive = 1))
              AND ($status IS NULL OR a.Status = $status)
              AND ($id IS NULL OR a.Id = $id)
            ORDER BY replace(s.SlotStart, ' ', 'T') DESC
            """;
        command.Parameters.AddWithValue("$user", userId);
        command.Parameters.AddWithValue("$role", role.ToString());
        command.Parameters.AddWithValue("$status", (object?)status?.ToString() ?? DBNull.Value);
        command.Parameters.AddWithValue("$id", (object?)id ?? DBNull.Value);

        var results = new List<Appointment>();
        using var reader = command.ExecuteReader();
        while (reader.Read())
        {
            results.Add(new Appointment
            {
                Id = reader.GetInt32(0),
                PatientId = reader.GetInt32(1),
                SlotId = reader.GetInt32(2),
                Reason = reader.GetString(3),
                Status = Enum.Parse<AppointmentStatus>(reader.GetString(4)),
                CreatedAt = reader.GetDateTime(5),
                PatientName = reader.GetString(6),
                PatientPhone = reader.GetString(7),
                DentistId = reader.GetInt32(8),
                DentistName = reader.GetString(9),
                DentistSpecialty = reader.GetString(10),
                Room = reader.GetString(11),
                SlotStart = reader.GetDateTime(12),
                SlotEnd = reader.GetDateTime(13),
                HasTreatment = !reader.IsDBNull(14)
            });
        }
        return results;
    }

    public IReadOnlyList<PatientOverview> GetPatients(int dentistId)
    {
        using var connection = createConnection();
        connection.Open();
        using var command = connection.CreateCommand();
        command.CommandText = """
            SELECT p.Id, p.FullName, p.Email, p.Phone, COUNT(*),
                   COUNT(CASE WHEN a.Status = 'Completed' THEN t.Id END),
                   MAX(CASE WHEN a.Status = 'Completed' THEN replace(s.SlotStart, ' ', 'T') END)
            FROM Appointments a
            JOIN Availability s ON s.Id = a.SlotId
            JOIN Users d ON d.Id = s.DentistId
            JOIN Users p ON p.Id = a.PatientId AND p.Role = 'Patient'
            LEFT JOIN Treatments t ON t.AppointmentId = a.Id
            WHERE d.Id = $dentist AND d.Role = 'Dentist' AND d.IsActive = 1
            GROUP BY p.Id
            """;
        command.Parameters.AddWithValue("$dentist", dentistId);
        using var reader = command.ExecuteReader();
        var patients = new List<PatientOverview>();
        while (reader.Read())
        {
            patients.Add(new PatientOverview(reader.GetInt32(0), reader.GetString(1),
                reader.GetString(2), reader.GetString(3), reader.GetInt32(4), reader.GetInt32(5),
                reader.IsDBNull(6) ? null : reader.GetDateTime(6)));
        }
        return patients;
    }

    public Appointment? Save(int patientId, int slotId, string reason, int? appointmentId = null)
    {
        using var connection = createConnection();
        connection.Open();
        // Reserve the write before checking both calendars.
        using var transaction = connection.BeginTransaction(deferred: false);
        using var command = connection.CreateCommand();
        command.Transaction = transaction;
        command.Parameters.AddWithValue("$patient", patientId);
        command.Parameters.AddWithValue("$slot", slotId);
        command.Parameters.AddWithValue("$id", (object?)appointmentId ?? DBNull.Value);
        command.CommandText = """
            SELECT s.SlotStart
            FROM Availability s
            JOIN DentistProfiles f ON f.UserId = s.DentistId
            JOIN Users d ON d.Id = f.UserId
            JOIN Users p ON p.Id = $patient
            WHERE s.Id = $slot AND d.Role = 'Dentist' AND d.IsActive = 1
              AND p.Role = 'Patient' AND p.IsActive = 1
              AND NOT EXISTS (
                  SELECT 1 FROM Appointments a JOIN Availability other ON other.Id = a.SlotId
                  WHERE a.Status IN ('Pending', 'Confirmed', 'Completed')
                    AND ($id IS NULL OR a.Id <> $id)
                    AND (a.PatientId = $patient OR other.DentistId = s.DentistId)
                    AND replace(other.SlotStart, ' ', 'T') < replace(s.SlotEnd, ' ', 'T')
                    AND replace(other.SlotEnd, ' ', 'T') > replace(s.SlotStart, ' ', 'T')
              )
            """;
        using (var reader = command.ExecuteReader())
        {
            if (!reader.Read() || reader.GetDateTime(0) <= DateTime.Now)
                return null;
        }

        command.Parameters.AddWithValue("$reason", reason.Trim());
        if (appointmentId.HasValue)
        {
            command.CommandText = """
                UPDATE Appointments SET SlotId = $slot, Reason = $reason, Status = 'Pending'
                WHERE Id = $id AND PatientId = $patient AND Status IN ('Pending', 'Confirmed')
                RETURNING Id
                """;
        }
        else
        {
            command.CommandText = """
                INSERT INTO Appointments (PatientId, SlotId, Reason, Status, CreatedAt)
                VALUES ($patient, $slot, $reason, 'Pending', $now)
                RETURNING Id
                """;
            command.Parameters.AddWithValue("$now", DateTime.Now.ToString("yyyy-MM-ddTHH:mm:ss.FFFFFFF", CultureInfo.InvariantCulture));
        }

        var result = command.ExecuteScalar();
        if (result is null)
            return null;

        var saved = ReadRows(connection, patientId, UserRole.Patient, null, Convert.ToInt32(result), transaction).Single();
        transaction.Commit();
        return saved;
    }

    public bool ChangeStatus(int appointmentId, int userId, AppointmentStatus target)
    {
        using var connection = createConnection();
        connection.Open();
        using var command = connection.CreateCommand();
        // Check ownership and the previous status at the time of the update.
        command.CommandText = """
            UPDATE Appointments SET Status = $target
            WHERE Id = $id AND EXISTS (
                SELECT 1 FROM Users u JOIN Availability s ON s.Id = Appointments.SlotId
                WHERE u.Id = $user AND u.IsActive = 1 AND (
                    (u.Role = 'Patient' AND u.Id = Appointments.PatientId
                     AND $target = 'Cancelled' AND Appointments.Status IN ('Pending', 'Confirmed'))
                    OR
                    (u.Role = 'Dentist' AND u.Id = s.DentistId AND (
                        ($target IN ('Confirmed', 'Rejected') AND Appointments.Status = 'Pending')
                        OR ($target = 'Completed' AND Appointments.Status = 'Confirmed'
                            AND replace(s.SlotStart, ' ', 'T') <= $now)
                    ))
                )
            )
            """;
        command.Parameters.AddWithValue("$id", appointmentId);
        command.Parameters.AddWithValue("$user", userId);
        command.Parameters.AddWithValue("$target", target.ToString());
        command.Parameters.AddWithValue("$now", DateTime.Now.ToString("yyyy-MM-ddTHH:mm:ss.FFFFFFF", CultureInfo.InvariantCulture));
        return command.ExecuteNonQuery() == 1;
    }
}
