using System.Globalization;
using System.Reflection;
using System.Text;
using Microsoft.VisualBasic.FileIO;
using DentaCare.Controls.Dentist;
static class ReportsTests
{
    public static void Run()
    {
        var method = typeof(ReportsControl).GetMethod("CsvRow", BindingFlags.Static | BindingFlags.NonPublic);
        string Row(params string[] fields) => (string)method.Invoke(null, new object[] { fields });
        foreach (var (culture, sep) in new[] { ("tr-TR", ";"), ("en-US", ",") })
        {
            CultureInfo.CurrentCulture = new CultureInfo(culture);
            if (Row("Metric", "Value") != "Metric" + sep + "Value") throw new Exception(culture);
            string[] cells = { "Ayşe İğdır", "a,b;c", "a\"b", "a\r\nb", "", "33%" };
            var file = Path.GetTempFileName();
            try
            {
                File.WriteAllText(file, Row(cells), new UTF8Encoding(true));
                if (!File.ReadAllBytes(file).Take(3).SequenceEqual(new byte[] { 239, 187, 191 })) throw new Exception("bom");
                using var parser = new TextFieldParser(file);
                parser.SetDelimiters(sep);
                if (!cells.SequenceEqual(parser.ReadFields())) throw new Exception("roundtrip");
                foreach (var f in new[] { "=1", "+1", "-1", "@x", " \t=1", "\r\n+2" })
                    if (!Row(f).TrimStart('"').StartsWith("'")) throw new Exception("formula");
                Console.WriteLine("PASS " + culture);
            }
            finally { File.Delete(file); }
        }
        using var report = new ReportsControl();
        report.CreateControl();
        var row = (TableLayoutPanel)report.Controls[0].Controls[1];
        int count = 0;
        foreach (Control card in row.Controls) card.Invalidated += (_, e) => { if (e.InvalidRect.Contains(card.ClientRectangle)) count++; };
        foreach (int w in new[] { 900, 710, 1200, 850 }) { report.Size = new Size(w, 570); using var b = new Bitmap(w, 570); report.DrawToBitmap(b, report.ClientRectangle); }
        Console.WriteLine($"Cards {row.Controls.Count}, full invalidations {count}");
        if (count < 12) throw new Exception("resize");

        Console.WriteLine("PASS report resize");
    }
}
