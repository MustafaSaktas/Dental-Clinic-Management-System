# DentaCare integration checks

Windows, .NET 10 SDK and an interactive desktop are required. Run from the repository root.

```powershell
dotnet run --project Tests/Tests.csproj -c Release
```

The runner starts each suite in a separate STA process. Test accounts and SQLite files are temporary. Integration and Reopen share one unique database across two processes. Run the full suite without arguments for this pair. Other suites can run separately, for example with `-- Registration`.

Run `dotnet run --project Tests/Tests.csproj -c Release -- Security` to check account isolation, concurrent bookings, database errors and CSV escaping. The suite locks only its own temporary SQLite file and uses a temporary language preference.

A failed assertion ends the run with a nonzero exit code. The WinForms tests open test windows briefly. Screenshots remain in the ignored build output. Export.cs mirrors the report writer without the native save dialog. Keep it in sync with ReportsControl. The Security suite also calls the production CSV row formatter directly. Excel and external UI Automation are separate checks.
