# DentaCare SQLite integration

`Program.InitializeServices` runs `DatabaseInitializer` before registering all six SQLite services in `AppServices`. The repositories share a connection factory. Treatment and appointment services share one appointment repository, and reports use those same two services. The mock implementations remain available for development.

## First run

- The application uses `%LOCALAPPDATA%\DentaCare\dentacare.db` and applies `Resources/Database/schema.sql` on startup. Existing records are retained.
- A trusted clinic operator should run the application first under the intended Windows account. Initial Clinic Setup requests passwords only for missing initial dentist accounts. Exit cancels setup.
- Setup checks existing accounts and profiles. SQLite `user_version` 1 marks completed setup in the same transaction. Keep it nonzero in future migrations so deleting an account cannot reopen setup.
- Patient registration creates a patient account. Booking requires an active dentist, a matching `DentistProfiles` row and a future slot. Dentists manage slots in their portal.
- Passwords are hashed by `PasswordHelper`. Keep credentials out of source files and logs.

## Testing

Use a separate temporary database for integration tests. Pass the same SQLite connection factory to the initializer and all repositories with foreign keys enabled. Never mix mock and SQLite services in a session.
