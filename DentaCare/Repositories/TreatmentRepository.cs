using System.Globalization;
using DentaCare.Data;
using DentaCare.Models;
using Microsoft.Data.Sqlite;

namespace DentaCare.Repositories;

public class TreatmentRepository
{
    private readonly Func<SqliteConnection> createConnection;

    public TreatmentRepository() : this(Database.CreateConnection) { }

    public TreatmentRepository(Func<SqliteConnection> createConnection)
    {
        this.createConnection = createConnection;
    }

    public Treatment? GetById(int id, int userId, UserRole role) =>
        Read(userId, role, id: id).FirstOrDefault();

    public Treatment? GetByAppointment(int appointmentId, int userId, UserRole role) =>
        Read(userId, role, appointmentId: appointmentId).FirstOrDefault();

    public IReadOnlyList<Treatment> GetForPatient(int patientId) => Read(patientId, UserRole.Patient);

    public IReadOnlyList<Treatment> GetForDentist(int dentistId, int? patientId = null) =>
        Read(dentistId, UserRole.Dentist, patientId: patientId);

    private List<Treatment> Read(int userId, UserRole role, int? id = null, int? appointmentId = null,
        int? patientId = null)
    {
        using var connection = createConnection();
        connection.Open();
        using var command = connection.CreateCommand();
        command.CommandText = """
            SELECT t.Id, t.AppointmentId, t.ProcedureName, t.ToothNumber, t.Notes, t.CreatedAt,
                   p.FullName, d.FullName, s.SlotStart
            FROM Treatments t
            JOIN Appointments a ON a.Id = t.AppointmentId
            JOIN Users p ON p.Id = a.PatientId AND p.Role = 'Patient'
            JOIN Availability s ON s.Id = a.SlotId
            JOIN Users d ON d.Id = s.DentistId AND d.Role = 'Dentist'
            WHERE (($role = 'Patient' AND p.Id = $user AND p.IsActive = 1)
                OR ($role = 'Dentist' AND d.Id = $user AND d.IsActive = 1))
              AND ($id IS NULL OR t.Id = $id)
              AND ($appointment IS NULL OR a.Id = $appointment)
              AND ($patient IS NULL OR p.Id = $patient)
            ORDER BY replace(s.SlotStart, ' ', 'T') DESC
            """;
        command.Parameters.AddWithValue("$user", userId);
        command.Parameters.AddWithValue("$role", role.ToString());
        command.Parameters.AddWithValue("$id", (object?)id ?? DBNull.Value);
        command.Parameters.AddWithValue("$appointment", (object?)appointmentId ?? DBNull.Value);
        command.Parameters.AddWithValue("$patient", (object?)patientId ?? DBNull.Value);

        using var reader = command.ExecuteReader();
        var results = new List<Treatment>();
        while (reader.Read())
        {
            results.Add(new Treatment
            {
                Id = reader.GetInt32(0),
                AppointmentId = reader.GetInt32(1),
                ProcedureName = reader.GetString(2),
                ToothNumber = reader.GetString(3),
                Notes = reader.GetString(4),
                CreatedAt = reader.GetDateTime(5),
                PatientName = reader.GetString(6),
                DentistName = reader.GetString(7),
                AppointmentDate = reader.GetDateTime(8)
            });
        }
        return results;
    }

    public bool Save(int dentistId, Treatment treatment)
    {
        using var connection = createConnection();
        connection.Open();
        using var command = connection.CreateCommand();
        // Check ownership at write time and preserve the original creation date on edits.
        command.CommandText = """
            INSERT INTO Treatments (AppointmentId, ProcedureName, ToothNumber, Notes, CreatedAt)
            SELECT a.Id, $procedure, $tooth, $notes, $now
            FROM Appointments a
            JOIN Users p ON p.Id = a.PatientId AND p.Role = 'Patient'
            JOIN Availability s ON s.Id = a.SlotId
            JOIN Users d ON d.Id = s.DentistId
            WHERE a.Id = $appointment AND a.Status = 'Completed'
              AND replace(s.SlotStart, ' ', 'T') <= $now
              AND d.Id = $dentist AND d.Role = 'Dentist' AND d.IsActive = 1
            ON CONFLICT(AppointmentId) DO UPDATE SET
                ProcedureName = excluded.ProcedureName,
                ToothNumber = excluded.ToothNumber,
                Notes = excluded.Notes
            RETURNING Id, CreatedAt
            """;
        command.Parameters.AddWithValue("$dentist", dentistId);
        command.Parameters.AddWithValue("$appointment", treatment.AppointmentId);
        command.Parameters.AddWithValue("$procedure", treatment.ProcedureName);
        command.Parameters.AddWithValue("$tooth", treatment.ToothNumber);
        command.Parameters.AddWithValue("$notes", treatment.Notes);
        command.Parameters.AddWithValue("$now", DateTime.Now.ToString("yyyy-MM-ddTHH:mm:ss.FFFFFFF", CultureInfo.InvariantCulture));
        using var reader = command.ExecuteReader();
        if (!reader.Read())
            return false;

        treatment.Id = reader.GetInt32(0);
        treatment.CreatedAt = reader.GetDateTime(1);
        return true;
    }

    public bool Delete(int treatmentId, int dentistId)
    {
        using var connection = createConnection();
        connection.Open();
        using var command = connection.CreateCommand();
        command.CommandText = """
            DELETE FROM Treatments WHERE Id = $id AND AppointmentId IN (
                SELECT a.Id FROM Appointments a
                JOIN Users p ON p.Id = a.PatientId AND p.Role = 'Patient'
                JOIN Availability s ON s.Id = a.SlotId
                JOIN Users d ON d.Id = s.DentistId
                WHERE d.Id = $dentist AND d.Role = 'Dentist' AND d.IsActive = 1
                  AND a.Status = 'Completed'
            )
            """;
        command.Parameters.AddWithValue("$id", treatmentId);
        command.Parameters.AddWithValue("$dentist", dentistId);
        return command.ExecuteNonQuery() == 1;
    }
}
