using DentaCare.Helpers;
using DentaCare.Models;

namespace DentaCare.Controls.Dentist;

public class PatientManagementControl : UserControl
{
    private readonly TextBox _txtSearch;
    private readonly DataGridView _gridPatients;
    private readonly DataGridView _gridTreatments;
    private readonly Label _lblSelectedPatient;
    private List<PatientOverview> _patients = [];
    private bool _isLoading;

    public PatientManagementControl()
    {
        BackColor = ThemeManager.Background;
        Font = ThemeManager.FontBody;

        var split = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            RowCount = 2,
            ColumnCount = 1
        };
        split.RowStyles.Add(new RowStyle(SizeType.Percent, 58));
        split.RowStyles.Add(new RowStyle(SizeType.Percent, 42));

        // Top: Patient directory
        var topCard = ThemeManager.CreateCard(new Padding(18));
        topCard.Dock = DockStyle.Fill;
        topCard.Margin = new Padding(0, 0, 0, 12);

        var searchBar = new Panel { Dock = DockStyle.Top, Height = 46 };
        searchBar.Controls.Add(new Label
        {
            Text = "My Patients",
            Font = ThemeManager.FontHeading,
            ForeColor = ThemeManager.TextPrimary,
            Dock = DockStyle.Left,
            AutoSize = true,
            Padding = new Padding(0, 6, 0, 0)
        });

        _txtSearch = ThemeManager.CreateInputTextBox();
        _txtSearch.Width = 260;
        _txtSearch.PlaceholderText = "Search by name, email, phone...";
        _txtSearch.Anchor = AnchorStyles.Top | AnchorStyles.Right;
        _txtSearch.Location = new Point(searchBar.Width - 264, 6);
        _txtSearch.TextChanged += (_, _) => LoadPatients();
        searchBar.Resize += (_, _) => _txtSearch.Location = new Point(searchBar.Width - 264, 6);
        searchBar.Controls.Add(_txtSearch);

        _gridPatients = ThemeManager.CreateStyledGrid();
        _gridPatients.Columns.Add("Name", "Patient Name");
        _gridPatients.Columns.Add("Email", "Email");
        _gridPatients.Columns["Email"]!.FillWeight = 120;
        _gridPatients.Columns.Add("Phone", "Phone");
        _gridPatients.Columns.Add("Visits", "Appointments");
        _gridPatients.Columns["Visits"]!.FillWeight = 65;
        _gridPatients.Columns.Add("Treatments", "Treatments");
        _gridPatients.Columns["Treatments"]!.FillWeight = 65;
        _gridPatients.Columns.Add("LastVisit", "Last Visit");
        _gridPatients.Columns["LastVisit"]!.FillWeight = 80;
        _gridPatients.SelectionChanged += (_, _) => { if (!_isLoading) LoadPatientTreatments(); };

        topCard.Controls.Add(_gridPatients);
        topCard.Controls.Add(searchBar);

        // Bottom: Selected patient treatments
        var bottomCard = ThemeManager.CreateCard(new Padding(18));
        bottomCard.Dock = DockStyle.Fill;

        _lblSelectedPatient = new Label
        {
            Text = "Patient Treatment History",
            Font = ThemeManager.FontSubheading,
            ForeColor = ThemeManager.TextPrimary,
            Dock = DockStyle.Top,
            Height = 32
        };

        _gridTreatments = ThemeManager.CreateStyledGrid();
        _gridTreatments.Columns.Add("Date", "Date");
        _gridTreatments.Columns["Date"]!.FillWeight = 80;
        _gridTreatments.Columns.Add("Procedure", "Procedure");
        _gridTreatments.Columns["Procedure"]!.FillWeight = 120;
        _gridTreatments.Columns.Add("Tooth", "Tooth #");
        _gridTreatments.Columns["Tooth"]!.FillWeight = 55;
        _gridTreatments.Columns.Add("Notes", "Clinical Notes");
        _gridTreatments.Columns["Notes"]!.FillWeight = 180;

        bottomCard.Controls.Add(_gridTreatments);
        bottomCard.Controls.Add(_lblSelectedPatient);

        split.Controls.Add(topCard, 0, 0);
        split.Controls.Add(bottomCard, 0, 1);
        Controls.Add(split);
    }

    public void RefreshData()
    {
        LoadPatients();
    }

    private void LoadPatients()
    {
        if (SessionManager.CurrentUser is null) return;
        _isLoading = true;
        try
        {
            _patients = AppServices.Appointments.GetPatientsForDentist(SessionManager.CurrentUser.Id, _txtSearch.Text).ToList();
            _gridPatients.Rows.Clear();
            foreach (var p in _patients)
            {
                _gridPatients.Rows.Add(
                    p.FullName,
                    p.Email,
                    p.Phone,
                    p.TotalAppointments,
                    p.CompletedTreatments,
                    p.LastVisit.HasValue ? p.LastVisit.Value.ToString("dd MMM yyyy") : "—");
            }
        }
        finally
        {
            _isLoading = false;
        }
        LoadPatientTreatments();
    }

    private void LoadPatientTreatments()
    {
        _gridTreatments.Rows.Clear();
        if (_gridPatients.CurrentRow is null || _gridPatients.CurrentRow.Index >= _patients.Count)
        {
            Language.Set(_lblSelectedPatient, "Patient Treatment History");
            return;
        }

        var patient = _patients[_gridPatients.CurrentRow.Index];
        Language.Bind(_lblSelectedPatient, () => Language.Format("Treatment History — {0}", patient.FullName));
        var records = AppServices.Treatments.GetPatientTreatments(patient.PatientId);
        foreach (var t in records)
            _gridTreatments.Rows.Add(t.AppointmentDate.ToString("dd MMM yyyy"), t.ProcedureName, t.ToothNumber, t.Notes);
    }
}
