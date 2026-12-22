// CSV test fixture based on ReportsControl, without the native file dialog.
using System.Globalization;
using System.Text;
using DentaCare.Helpers;
static class Export
{
    public static void Write(int dentistId, string path)
    {
        var statusStats = AppServices.Reports.GetStatusBreakdown(dentistId);
        var treatmentStats = AppServices.Reports.GetTreatmentBreakdown(dentistId);
        var appointments = AppServices.Appointments.GetDentistAppointments(dentistId);

        int totalAppts = statusStats.Sum(s => s.Value);
        int completed = statusStats.FirstOrDefault(s => s.Label == "Completed")?.Value ?? 0;
        int totalTreatments = treatmentStats.Sum(t => t.Value);
        double rate = totalAppts == 0 ? 0 : (completed * 100.0) / totalAppts;

        var sb = new StringBuilder();
        sb.AppendLine("DentaCare Clinic Report");
        sb.AppendLine(CsvRow("Dentist", SessionManager.CurrentUser.FullName));
        sb.AppendLine(CsvRow("Generated At", DateTime.Now.ToString("yyyy-MM-dd HH:mm")));
        sb.AppendLine();

        sb.AppendLine("SUMMARY");
        sb.AppendLine(CsvRow("Metric", "Value"));
        sb.AppendLine(CsvRow("Total Appointments", totalAppts.ToString()));
        sb.AppendLine(CsvRow("Total Treatments", totalTreatments.ToString()));
        sb.AppendLine(CsvRow("Completion Rate", $"{rate:0}%"));
        sb.AppendLine();

        sb.AppendLine("APPOINTMENTS BY STATUS");
        sb.AppendLine(CsvRow("Status", "Count"));
        foreach (var s in statusStats)
            sb.AppendLine(CsvRow(s.Label, s.Value.ToString()));
        sb.AppendLine();

        sb.AppendLine("TREATMENTS BY PROCEDURE");
        sb.AppendLine(CsvRow("Procedure", "Count"));
        foreach (var t in treatmentStats)
            sb.AppendLine(CsvRow(t.Label, t.Value.ToString()));
        sb.AppendLine();

        sb.AppendLine("APPOINTMENT DETAILS");
        sb.AppendLine(CsvRow("ID", "Date & Time", "Patient", "Phone", "Reason", "Status"));
        foreach (var a in appointments)
        {
            // A text prefix avoids Excel dropping leading zeros without using a formula.
            string phone = a.PatientPhone?.Trim() ?? "";
            if (phone.StartsWith('0')) phone = "'" + phone;
            sb.AppendLine(CsvRow(a.Id.ToString(), a.TimeDisplay, a.PatientName, phone, a.Reason, a.Status.ToString()));
        }

        // UTF-8 with BOM so Microsoft Excel renders Turkish/special characters properly
        File.WriteAllText(path, sb.ToString(), new UTF8Encoding(encoderShouldEmitUTF8Identifier: true));

    }
    private static string CsvRow(params string[] fields)
    {
        string separator = CultureInfo.CurrentCulture.TextInfo.ListSeparator;
        return string.Join(separator, fields.Select(value => EscapeCsv(value, separator)));
    }

    private static string EscapeCsv(string value, string separator)
    {
        if (string.IsNullOrEmpty(value)) return "";
        // CSV quoting alone does not prevent Excel from evaluating formulas.
        string trimmed = value.TrimStart();
        if (trimmed.Length > 0 && trimmed[0] is '=' or '+' or '-' or '@')
            value = "'" + value;
        if (value.Contains(separator) || value.Contains('"') || value.Contains('\n') || value.Contains('\r'))
            return $"\"{value.Replace("\"", "\"\"")}\"";
        return value;
    }
}
