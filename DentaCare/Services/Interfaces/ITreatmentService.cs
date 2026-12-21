using DentaCare.Models;

namespace DentaCare.Services.Interfaces;

public interface ITreatmentService
{
    IReadOnlyList<Treatment> GetPatientTreatments(int patientId);
    IReadOnlyList<Treatment> GetDentistTreatments(int dentistId);
    Treatment? GetTreatmentByAppointment(int appointmentId);
    ServiceResult<Treatment> SaveTreatment(int dentistId, int appointmentId, string procedureName, string toothNumber, string notes);
    ServiceResult DeleteTreatment(int treatmentId, int dentistId);
}
