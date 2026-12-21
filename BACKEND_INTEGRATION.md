# Backend Integration Guide (SQLite)

The entire **DentaCare** WinForms frontend talks **only** to the 6 interfaces in `DentaCare/Services/Interfaces/` (`IAuthService.cs`, `IDentistService.cs`, `IAvailabilityService.cs`, `IAppointmentService.cs`, `ITreatmentService.cs`, `IReportService.cs`).
Currently, `Program.cs` registers in-memory mock implementations so the UI can be run and tested immediately.

## How to Plug In the Real SQLite Backend

1. **Install NuGet Package:**
   ```bash
   dotnet add DentaCare/DentaCare.csproj package Microsoft.Data.Sqlite
   ```
2. **Database & Schema (`Data/`):**
   - Use `DentaCare/Resources/Database/schema.sql` to initialize the SQLite database file (`dentacare.db`).
   - A trusted clinic operator should run the application first under the intended Windows account. Initial Clinic Setup requests passwords only for missing initial dentist accounts. Exit cancels setup.
   - Setup checks existing accounts and profiles. SQLite `user_version` 1 marks completed setup in the same transaction. Keep it nonzero in future migrations so deleting an account cannot reopen setup.
   - Reference ER diagram: `docs/ER-Diagram.mmd`.
3. **Repositories (`Repositories/`):**
   - Implement CRUD classes using parameterized SQL queries:
     - `UserRepository`
     - `DentistRepository`
     - `AvailabilityRepository`
     - `AppointmentRepository`
     - `TreatmentRepository`
4. **Services (`Services/`):**
   - Implement the 6 interfaces in `Services/Interfaces/`:
     - `IAuthService` (real password hashing e.g. PBKDF2 / BCrypt, plus `IsUsernameAvailable(username)` case-insensitive uniqueness check matching `UNIQUE COLLATE NOCASE` in `Users`)
     - `IDentistService`
     - `IAvailabilityService` (overlap validation)
     - `IAppointmentService` (role checks, double-booking prevention, valid status transitions)
     - `ITreatmentService` (only for `Completed` appointments, 1 treatment per appointment)
     - `IReportService` (dashboard summaries & chart aggregations)
5. **Swap Registrations in `Program.cs`:**
   Replace the `Mock*Service` lines in `AppServices.Configure(...)` with your SQLite service instances. **Zero UI files need to be changed.**

## Demo Accounts (Mock Mode)

| Role | Username | Password |
| --- | --- | --- |
| Patient | `patient` | `1234` |
| Dentist | `dr.ayse` | `1234` |
| Dentist | `dr.mehmet` | `1234` |
