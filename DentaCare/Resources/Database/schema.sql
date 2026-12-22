-- DentaCare SQLite Schema (Reference for Backend Implementation)
-- Matches the 5 relational tables defined in docs/ER-Diagram.mmd

PRAGMA foreign_keys = ON;

CREATE TABLE IF NOT EXISTS Users (
    Id           INTEGER PRIMARY KEY AUTOINCREMENT,
    Username     TEXT    NOT NULL UNIQUE COLLATE NOCASE,
    PasswordHash TEXT    NOT NULL,
    FullName     TEXT    NOT NULL,
    Email        TEXT    NOT NULL,
    Phone        TEXT    NOT NULL DEFAULT '',
    Role         TEXT    NOT NULL CHECK (Role IN ('Patient', 'Dentist')),
    IsActive     INTEGER NOT NULL DEFAULT 1
);

CREATE TABLE IF NOT EXISTS DentistProfiles (
    UserId    INTEGER PRIMARY KEY,
    Specialty TEXT NOT NULL,
    Room      TEXT NOT NULL,
    FOREIGN KEY (UserId) REFERENCES Users(Id) ON DELETE CASCADE
);

CREATE TABLE IF NOT EXISTS Availability (
    Id        INTEGER PRIMARY KEY AUTOINCREMENT,
    DentistId INTEGER NOT NULL,
    SlotStart TEXT    NOT NULL, -- ISO-8601
    SlotEnd   TEXT    NOT NULL, -- ISO-8601
    CHECK (SlotEnd > SlotStart),
    FOREIGN KEY (DentistId) REFERENCES DentistProfiles(UserId) ON DELETE CASCADE
);

CREATE TABLE IF NOT EXISTS Appointments (
    Id        INTEGER PRIMARY KEY AUTOINCREMENT,
    PatientId INTEGER NOT NULL,
    SlotId    INTEGER NOT NULL,
    Reason    TEXT    NOT NULL,
    Status    TEXT    NOT NULL CHECK (Status IN ('Pending', 'Confirmed', 'Rejected', 'Cancelled', 'Completed')),
    CreatedAt TEXT    NOT NULL,
    FOREIGN KEY (PatientId) REFERENCES Users(Id) ON DELETE CASCADE,
    FOREIGN KEY (SlotId)    REFERENCES Availability(Id) ON DELETE CASCADE
);

-- Prevent double active bookings on the same slot
CREATE UNIQUE INDEX IF NOT EXISTS UX_Appointments_ActiveSlot
ON Appointments(SlotId)
WHERE Status IN ('Pending', 'Confirmed', 'Completed');

CREATE TABLE IF NOT EXISTS Treatments (
    Id            INTEGER PRIMARY KEY AUTOINCREMENT,
    AppointmentId INTEGER NOT NULL UNIQUE,
    ProcedureName TEXT    NOT NULL,
    ToothNumber   TEXT    NOT NULL DEFAULT '',
    Notes         TEXT    NOT NULL DEFAULT '',
    CreatedAt     TEXT    NOT NULL,
    FOREIGN KEY (AppointmentId) REFERENCES Appointments(Id) ON DELETE CASCADE
);
