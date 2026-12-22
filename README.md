# DentaCare

## Project overview

DentaCare is a C# desktop application for dental clinic management. It brings patient records, dentist profiles, appointment scheduling, treatment tracking and statistical reporting together in a Windows Forms application. The project was developed for a university Visual Programming course.

## Features and roles

| Role | What the user can do |
| --- | --- |
| Patient | Register, sign in, edit a profile, change a password, find a dentist, book a time slot, reschedule or cancel an appointment, and review personal treatment history. |
| Dentist | Manage working hours, review the appointment queue, confirm or reject requests, complete visits, view patients, manage treatment records and export reports to CSV. |

The application checks both calendars for overlapping appointments. A dentist can complete a confirmed visit once its scheduled start time arrives. Treatment records belong to completed visits.

## Technologies and system architecture

DentaCare targets `net10.0-windows` and uses Windows Forms, SQLite and Microsoft.Data.Sqlite 10.0.16.

Forms and controls call service interfaces through `AppServices`. Services check input, session ownership and scheduling rules. Repositories run parameterized SQL through connections created by `Data/Database.cs`. Reports use the appointment and treatment services. `Program.cs` configures the six SQLite-backed services at startup.

## Database tables and relationships

| Table | Relationship |
| --- | --- |
| Users | Stores patient and dentist accounts with unique usernames and salted password hashes. |
| DentistProfiles | Each profile references one dentist account through its unique UserId. |
| Availability | Each working time slot belongs to one dentist profile. |
| Appointments | Each appointment links a patient to a slot. Cancelled and rejected visits remain in history and release the slot. |
| Treatments | Each treatment references one appointment. An appointment can have at most one treatment record. |

The [SQLite schema](DentaCare/Resources/Database/schema.sql) is copied to the build output. The application creates the database at `%LOCALAPPDATA%\DentaCare\dentacare.db` for the current Windows user. Different Windows profiles have separate databases.

## Installation and setup

Use Windows with the .NET 10 SDK or a compatible newer SDK and the .NET 10 Windows Desktop Runtime. For Visual Studio, use a version that supports .NET 10 with the **.NET desktop development** workload.

From the repository root, restore the dependencies and build the application.

```powershell
dotnet restore DentaCare.sln
dotnet build DentaCare.sln -c Release
```

NuGet needs access to the package source or a populated local cache. No separate database server is required.

## Running the application

Open `DentaCare.sln` in Visual Studio and run the DentaCare project, or run this command from the repository root.

```powershell
dotnet run --project DentaCare/DentaCare.csproj -c Release
```

### Initial clinic setup

1. Have a trusted operator start the application under the Windows account that will hold the clinic database.
2. Set and confirm a password of at least eight characters for each missing initial dentist account. Select **Complete Setup**. Exiting cancels setup.
3. Sign in as a dentist and add future time slots in **Schedule**. Setup creates no sample appointments or working hours.
4. Sign out, register a patient and use **Book Appointment** to select an available slot.

Setup records completion in SQLite. Restarting preserves the accounts and clinical history. See the [integration notes](BACKEND_INTEGRATION.md) for startup details.

## Turkish and English language support

English is the initial default. Select **TR** or **ENG** during setup, at sign-in or in either portal. DentaCare remembers the preference in `%LOCALAPPDATA%\DentaCare\language.txt`. Changing language keeps the session active and leaves clinical text unchanged. CSV headers remain in English and the separator follows the current regional settings.

## Running automated tests

Run the test executable from an interactive Windows desktop. It opens test windows and uses temporary SQLite databases. The full run includes a second process that checks persistence.

```powershell
dotnet run --project Tests/Tests.csproj -c Release
```

See [Tests/README.md](Tests/README.md) for individual suites and export test limitations.

## Project contributors

- Eta — frontend design, patient portal, Windows Forms controls and navigation.
- Mustafa — SQLite infrastructure, authentication, repositories, services, dentist operations, reporting and integration.
