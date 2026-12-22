using DentaCare.Helpers;
using DentaCare.Models;

namespace DentaCare.Controls.Patient;

public class TreatmentHistoryControl : UserControl
{
    private readonly DataGridView _grid;
    private readonly Label _lblNotes;
    private List<Treatment> _rows = [];

    public TreatmentHistoryControl()
    {
        BackColor = ThemeManager.Background;
        Font = ThemeManager.FontBody;

        var split = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            RowCount = 2,
            ColumnCount = 1
        };
        split.RowStyles.Add(new RowStyle(SizeType.Percent, 72));
        split.RowStyles.Add(new RowStyle(SizeType.Percent, 28));

        var gridCard = ThemeManager.CreateCard(new Padding(18));
        gridCard.Dock = DockStyle.Fill;
        gridCard.Margin = new Padding(0, 0, 0, 12);

        gridCard.Controls.Add(new Label
        {
            Text = "Past Dental Treatments",
            Font = ThemeManager.FontHeading,
            ForeColor = ThemeManager.TextPrimary,
            Dock = DockStyle.Top,
            Height = 36
        });

        _grid = ThemeManager.CreateStyledGrid();
        _grid.Columns.Add("Date", "Date");
        _grid.Columns["Date"]!.FillWeight = 85;
        _grid.Columns.Add("Procedure", "Procedure");
        _grid.Columns["Procedure"]!.FillWeight = 120;
        _grid.Columns.Add("Tooth", "Tooth #");
        _grid.Columns["Tooth"]!.FillWeight = 60;
        _grid.Columns.Add("Dentist", "Dentist");
        _grid.Columns["Dentist"]!.FillWeight = 100;
        _grid.SelectionChanged += (_, _) => ShowSelectedNotes();

        gridCard.Controls.Add(_grid);
        _grid.BringToFront();

        var detailCard = ThemeManager.CreateCard(new Padding(18));
        detailCard.Dock = DockStyle.Fill;

        detailCard.Controls.Add(new Label
        {
            Text = "Dentist Clinical Notes",
            Font = ThemeManager.FontSubheading,
            ForeColor = ThemeManager.TextPrimary,
            Dock = DockStyle.Top,
            Height = 28
        });

        _lblNotes = new Label
        {
            Text = "Select a treatment row above to inspect notes.",
            Font = new Font("Segoe UI", 10F),
            ForeColor = ThemeManager.TextMuted,
            Dock = DockStyle.Fill,
            Padding = new Padding(0, 6, 0, 0)
        };
        detailCard.Controls.Add(_lblNotes);
        _lblNotes.BringToFront();

        split.Controls.Add(gridCard, 0, 0);
        split.Controls.Add(detailCard, 0, 1);
        Controls.Add(split);
    }

    public void RefreshData()
    {
        if (SessionManager.CurrentUser is null) return;

        _rows = AppServices.Treatments.GetPatientTreatments(SessionManager.CurrentUser.Id).ToList();
        _grid.Rows.Clear();
        foreach (var t in _rows)
            _grid.Rows.Add(t.AppointmentDate.ToString("dd MMM yyyy"), t.ProcedureName, t.ToothNumber, t.DentistName);

        ShowSelectedNotes();
    }

    private void ShowSelectedNotes()
    {
        if (_grid.CurrentRow is null || _grid.CurrentRow.Index >= _rows.Count)
        {
            _lblNotes.ForeColor = ThemeManager.TextMuted;
            Language.Set(_lblNotes, "No treatment selected.");
            return;
        }

        var t = _rows[_grid.CurrentRow.Index];
        _lblNotes.ForeColor = ThemeManager.TextPrimary;
        Language.Bind(_lblNotes, () =>
            $"{t.ProcedureName} ({Language.Text("Tooth")}: {t.ToothNumber}) — {t.DentistName}, " +
            t.AppointmentDate.ToString("dd MMM yyyy", Language.Culture) + "\n\n" +
            (string.IsNullOrWhiteSpace(t.Notes) ? Language.Text("No additional notes recorded.") : t.Notes));
    }
}
