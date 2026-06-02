using System.ComponentModel;
using ServiceReportRecorder.Data;
using ServiceReportRecorder.Models;
using ServiceReportRecorder.Reporting;

namespace ServiceReportRecorder;

public sealed class MainForm : Form
{
    private static readonly Color AccentColor = Color.FromArgb(31, 122, 140);
    private static readonly Color AccentDarkColor = Color.FromArgb(21, 90, 104);
    private static readonly Color BorderColor = Color.FromArgb(205, 216, 223);
    private static readonly Color PanelColor = Color.FromArgb(244, 247, 249);
    private static readonly Color FieldColor = Color.FromArgb(249, 251, 252);
    private static readonly Color TextColor = Color.FromArgb(23, 32, 42);
    private static readonly Color MutedColor = Color.FromArgb(93, 107, 120);

    private readonly ServiceReportRepository _repository;
    private readonly BindingList<ServiceReportItem> _items = [];
    private readonly BindingSource _reportListSource = new();
    private long _currentReportId;

    private readonly TextBox _searchBox = new();
    private readonly DataGridView _reportList = new();
    private readonly TextBox _reportNumberBox = new();
    private readonly DateTimePicker _reportDatePicker = new();
    private readonly ComboBox _typeBox = new();
    private readonly TextBox _companyBox = new();
    private readonly TextBox _contactBox = new();
    private readonly TextBox _addressBox = new();
    private readonly TextBox _phoneBox = new();
    private readonly TextBox _modelBox = new();
    private readonly CheckBox _doneBox = new();
    private readonly TextBox _noteBox = new();
    private readonly TextBox _engineerBox = new();
    private readonly TextBox _directorBox = new();
    private readonly TextBox _commentBox = new();
    private readonly DataGridView _itemsGrid = new();
    private readonly StatusStrip _statusStrip = new();
    private readonly ToolStripStatusLabel _statusLabel = new();

    public MainForm(ServiceReportRepository repository)
    {
        _repository = repository;
        Text = "Sunwell Global Service Report Recorder";
        Width = 1320;
        Height = 860;
        MinimumSize = new Size(1120, 760);
        StartPosition = FormStartPosition.CenterScreen;
        Font = new Font("Segoe UI", 9F);
        BackColor = Color.FromArgb(238, 242, 245);

        BuildUi();
        NewReport();
        RefreshReportList();
    }

    private void BuildUi()
    {
        SuspendLayout();
        var browser = BuildReportBrowser();
        var editor = BuildEditor();

        browser.Location = new Point(12, 12);
        browser.Size = new Size(300, 796);
        browser.Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left;

        editor.Location = new Point(324, 12);
        editor.Size = new Size(960, 796);
        editor.Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right;

        Controls.Add(browser);
        Controls.Add(editor);
        _statusStrip.Dock = DockStyle.Bottom;
        _statusStrip.Items.Add(_statusLabel);
        Controls.Add(_statusStrip);
        ResumeLayout(false);
    }

    private Control BuildReportBrowser()
    {
        var panel = new Panel
        {
            Name = "pnlReportBrowser",
            BackColor = PanelColor,
            BorderStyle = BorderStyle.FixedSingle
        };

        var title = new Label
        {
            Name = "lblSavedReports",
            Text = "Saved Reports",
            Font = new Font(Font.FontFamily, 13F, FontStyle.Bold),
            ForeColor = TextColor,
            Location = new Point(12, 12),
            Size = new Size(260, 28)
        };
        panel.Controls.Add(title);

        _searchBox.Name = "txtSearch";
        _searchBox.PlaceholderText = "Search company, report no., model...";
        _searchBox.Location = new Point(12, 48);
        _searchBox.Size = new Size(190, 26);
        _searchBox.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
        StyleTextInput(_searchBox);
        var searchButton = new Button
        {
            Name = "btnSearch",
            Text = "Search",
            Location = new Point(210, 46),
            Size = new Size(76, 30),
            Anchor = AnchorStyles.Top | AnchorStyles.Right
        };
        StyleSecondaryButton(searchButton);
        searchButton.Click += (_, _) => RefreshReportList();
        panel.Controls.Add(_searchBox);
        panel.Controls.Add(searchButton);

        _reportList.Name = "gridReportList";
        _reportList.Location = new Point(12, 88);
        _reportList.Size = new Size(274, 620);
        _reportList.Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right;
        _reportList.ReadOnly = true;
        _reportList.AllowUserToAddRows = false;
        _reportList.AllowUserToDeleteRows = false;
        _reportList.AutoGenerateColumns = false;
        _reportList.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
        _reportList.MultiSelect = false;
        _reportList.RowHeadersVisible = false;
        _reportList.BorderStyle = BorderStyle.FixedSingle;
        _reportList.BackgroundColor = Color.White;
        _reportList.GridColor = BorderColor;
        _reportList.EnableHeadersVisualStyles = false;
        _reportList.ColumnHeadersDefaultCellStyle.BackColor = Color.FromArgb(232, 243, 245);
        _reportList.ColumnHeadersDefaultCellStyle.ForeColor = TextColor;
        _reportList.ColumnHeadersDefaultCellStyle.Font = new Font(Font, FontStyle.Bold);
        _reportList.DefaultCellStyle.SelectionBackColor = Color.FromArgb(219, 239, 243);
        _reportList.DefaultCellStyle.SelectionForeColor = TextColor;
        _reportList.DataSource = _reportListSource;
        _reportList.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "No.", DataPropertyName = nameof(ServiceReport.ReportNumber), Width = 95 });
        _reportList.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Date", DataPropertyName = nameof(ServiceReport.ReportDate), Width = 85, DefaultCellStyle = new DataGridViewCellStyle { Format = "yyyy-MM-dd" } });
        _reportList.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Company", DataPropertyName = nameof(ServiceReport.Company), AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill });
        _reportList.CellDoubleClick += (_, _) => LoadSelectedReport();
        panel.Controls.Add(_reportList);

        var loadButton = new Button { Name = "btnLoad", Text = "Load", Location = new Point(12, 716), Size = new Size(76, 32), Anchor = AnchorStyles.Bottom | AnchorStyles.Left };
        var newButton = new Button { Name = "btnNew", Text = "New", Location = new Point(94, 716), Size = new Size(76, 32), Anchor = AnchorStyles.Bottom | AnchorStyles.Left };
        var deleteButton = new Button { Name = "btnDelete", Text = "Delete", Location = new Point(12, 754), Size = new Size(88, 32), Anchor = AnchorStyles.Bottom | AnchorStyles.Left };
        StyleSecondaryButton(loadButton);
        StylePrimaryButton(newButton);
        StyleSecondaryButton(deleteButton);
        loadButton.Click += (_, _) => LoadSelectedReport();
        newButton.Click += (_, _) => NewReport();
        deleteButton.Click += (_, _) => DeleteSelectedReport();
        panel.Controls.AddRange([loadButton, newButton, deleteButton]);

        return panel;
    }

    private Control BuildEditor()
    {
        var panel = new Panel
        {
            Name = "pnlEditor",
            BackColor = Color.White,
            AutoScroll = true,
            BorderStyle = BorderStyle.FixedSingle
        };

        var header = new Label
        {
            Name = "lblTitle",
            Text = "Service Report",
            Font = new Font(Font.FontFamily, 18, FontStyle.Bold),
            ForeColor = TextColor,
            Location = new Point(16, 12),
            Size = new Size(420, 36)
        };
        var subheader = new Label
        {
            Name = "lblSubtitle",
            Text = "Customer details, equipment, service work, and approval in one workspace.",
            Location = new Point(18, 48),
            Size = new Size(620, 22),
            ForeColor = MutedColor,
        };

        var statusBadge = new Label
        {
            Name = "lblStatusBadge",
            Text = "OPEN",
            TextAlign = ContentAlignment.MiddleCenter,
            BackColor = Color.FromArgb(232, 243, 245),
            ForeColor = AccentDarkColor,
            Font = new Font(Font, FontStyle.Bold),
            Location = new Point(878, 16),
            Size = new Size(72, 30),
            Anchor = AnchorStyles.Top | AnchorStyles.Right
        };
        panel.Controls.AddRange([header, subheader, statusBadge]);
        panel.Controls.Add(BuildDetailsPanel());
        panel.Controls.Add(BuildItemsPanel());
        panel.Controls.Add(BuildSummaryPanel());
        panel.Controls.Add(BuildActionButtons());

        return panel;
    }

    private Control BuildDetailsPanel()
    {
        var container = CreateSection("grpCustomerEquipment", "Customer And Equipment", new Point(16, 84), new Size(934, 178));

        _typeBox.DropDownStyle = ComboBoxStyle.DropDownList;
        _typeBox.DataSource = Enum.GetValues<ReportType>();
        _reportDatePicker.Format = DateTimePickerFormat.Custom;
        _reportDatePicker.CustomFormat = "yyyy-MM-dd";

        _reportNumberBox.Name = "txtReportNumber";
        _reportDatePicker.Name = "dtpReportDate";
        _typeBox.Name = "cmbReportType";
        _companyBox.Name = "txtCompany";
        _contactBox.Name = "txtContact";
        _addressBox.Name = "txtAddress";
        _phoneBox.Name = "txtPhone";
        _modelBox.Name = "txtModel";

        SetBounds(_reportNumberBox, 118, 30, 240, 26);
        SetBounds(_reportDatePicker, 470, 30, 150, 26);
        SetBounds(_typeBox, 730, 30, 180, 26);
        SetBounds(_companyBox, 118, 68, 300, 26);
        SetBounds(_contactBox, 535, 68, 225, 26);
        SetBounds(_phoneBox, 118, 106, 220, 26);
        SetBounds(_modelBox, 535, 106, 225, 26);
        SetBounds(_addressBox, 118, 142, 792, 26);

        StyleTextInput(_reportNumberBox);
        StyleTextInput(_companyBox);
        StyleTextInput(_contactBox);
        StyleTextInput(_addressBox);
        StyleTextInput(_phoneBox);
        StyleTextInput(_modelBox);
        StyleCombo(_typeBox);

        container.Controls.AddRange([
            CreateLabel("lblReportNumber", "Report No.", 18, 32, 95, 23),
            _reportNumberBox,
            CreateLabel("lblReportDate", "Date", 390, 32, 65, 23),
            _reportDatePicker,
            CreateLabel("lblType", "Type", 675, 32, 60, 23),
            _typeBox,
            CreateLabel("lblCompany", "Company", 18, 70, 95, 23),
            _companyBox,
            CreateLabel("lblContact", "Contact", 450, 70, 80, 23),
            _contactBox,
            CreateLabel("lblPhone", "Phone", 18, 108, 95, 23),
            _phoneBox,
            CreateLabel("lblModel", "Model No.", 450, 108, 80, 23),
            _modelBox,
            CreateLabel("lblAddress", "Address", 18, 144, 95, 23),
            _addressBox
        ]);
        return container;
    }

    private Control BuildItemsPanel()
    {
        var container = CreateSection("grpWorkItems", "Service Work Items", new Point(16, 278), new Size(934, 350));
        container.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
        _itemsGrid.Name = "gridWorkItems";
        _itemsGrid.Location = new Point(14, 28);
        _itemsGrid.Size = new Size(906, 312);
        _itemsGrid.Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right;
        _itemsGrid.Font = Font;
        _itemsGrid.AutoGenerateColumns = false;
        _itemsGrid.AllowUserToAddRows = true;
        _itemsGrid.AllowUserToDeleteRows = true;
        _itemsGrid.RowHeadersWidth = 28;
        _itemsGrid.BorderStyle = BorderStyle.None;
        _itemsGrid.BackgroundColor = Color.White;
        _itemsGrid.GridColor = BorderColor;
        _itemsGrid.EnableHeadersVisualStyles = false;
        _itemsGrid.ColumnHeadersDefaultCellStyle.BackColor = Color.FromArgb(244, 247, 249);
        _itemsGrid.ColumnHeadersDefaultCellStyle.ForeColor = TextColor;
        _itemsGrid.ColumnHeadersDefaultCellStyle.Font = new Font(Font, FontStyle.Bold);
        _itemsGrid.DefaultCellStyle.SelectionBackColor = Color.FromArgb(219, 239, 243);
        _itemsGrid.DefaultCellStyle.SelectionForeColor = TextColor;
        _itemsGrid.DataSource = _items;
        _itemsGrid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Item", DataPropertyName = nameof(ServiceReportItem.ItemNumber), Width = 55 });
        _itemsGrid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Description", DataPropertyName = nameof(ServiceReportItem.Description), AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill, FillWeight = 180 });
        _itemsGrid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Action By", DataPropertyName = nameof(ServiceReportItem.ActionBy), Width = 110 });
        _itemsGrid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Added Date", DataPropertyName = nameof(ServiceReportItem.AddedDate), Width = 105, DefaultCellStyle = new DataGridViewCellStyle { Format = "yyyy-MM-dd" } });
        _itemsGrid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Est. Completion", DataPropertyName = nameof(ServiceReportItem.EstimatedCompletionDate), Width = 120, DefaultCellStyle = new DataGridViewCellStyle { Format = "yyyy-MM-dd" } });
        _itemsGrid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Completed", DataPropertyName = nameof(ServiceReportItem.DateCompleted), Width = 105, DefaultCellStyle = new DataGridViewCellStyle { Format = "yyyy-MM-dd" } });
        _itemsGrid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Solution / Comments", DataPropertyName = nameof(ServiceReportItem.SolutionComments), AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill, FillWeight = 200 });
        container.Controls.Add(_itemsGrid);
        return container;
    }

    private Control BuildSummaryPanel()
    {
        var container = CreateSection("grpResultApproval", "Result And Approval", new Point(16, 644), new Size(934, 108));
        container.Anchor = AnchorStyles.Left | AnchorStyles.Right | AnchorStyles.Bottom;

        _doneBox.Name = "chkDone";
        _noteBox.Name = "txtNote";
        _engineerBox.Name = "txtEngineer";
        _directorBox.Name = "txtDirector";
        _commentBox.Name = "txtComment";
        _noteBox.Multiline = true;
        _commentBox.Multiline = true;
        SetBounds(_doneBox, 118, 30, 120, 26);
        SetBounds(_noteBox, 318, 26, 592, 30);
        SetBounds(_engineerBox, 118, 68, 210, 26);
        SetBounds(_directorBox, 420, 68, 210, 26);
        SetBounds(_commentBox, 720, 64, 190, 30);
        StyleTextInput(_noteBox);
        StyleTextInput(_engineerBox);
        StyleTextInput(_directorBox);
        StyleTextInput(_commentBox);
        _doneBox.Text = "Completed";
        _doneBox.ForeColor = TextColor;

        container.Controls.AddRange([
            CreateLabel("lblDone", "Done", 18, 32, 95, 23),
            _doneBox,
            CreateLabel("lblNote", "Note", 265, 32, 50, 23),
            _noteBox,
            CreateLabel("lblEngineer", "Engineer", 18, 70, 95, 23),
            _engineerBox,
            CreateLabel("lblDirector", "Director", 350, 70, 70, 23),
            _directorBox,
            CreateLabel("lblComment", "Comment", 650, 70, 75, 23),
            _commentBox
        ]);
        return container;
    }

    private Control BuildActionButtons()
    {
        var buttons = new Panel
        {
            Name = "pnlActionButtons",
            Location = new Point(16, 754),
            Size = new Size(934, 42),
            Anchor = AnchorStyles.Left | AnchorStyles.Right | AnchorStyles.Bottom
        };
        var exportPdfButton = new Button { Name = "btnExportPdf", Text = "Export PDF", Location = new Point(784, 6), Size = new Size(130, 32), Anchor = AnchorStyles.Top | AnchorStyles.Right };
        var exportExcelButton = new Button { Name = "btnExportExcel", Text = "Export Excel", Location = new Point(642, 6), Size = new Size(136, 32), Anchor = AnchorStyles.Top | AnchorStyles.Right };
        var saveButton = new Button { Name = "btnSave", Text = "Save", Location = new Point(550, 6), Size = new Size(86, 32), Anchor = AnchorStyles.Top | AnchorStyles.Right };
        StyleSecondaryButton(exportPdfButton);
        StyleSecondaryButton(exportExcelButton);
        StylePrimaryButton(saveButton);
        exportPdfButton.Click += (_, _) => ExportPdf();
        exportExcelButton.Click += (_, _) => ExportExcel();
        saveButton.Click += (_, _) => SaveReport();
        buttons.Controls.AddRange([exportPdfButton, exportExcelButton, saveButton]);
        return buttons;
    }

    private static void SetBounds(Control control, int x, int y, int width, int height)
    {
        control.Location = new Point(x, y);
        control.Size = new Size(width, height);
    }

    private static Label CreateLabel(string name, string text, int x, int y, int width, int height)
    {
        var baseFont = SystemFonts.MessageBoxFont ?? Control.DefaultFont;
        return new Label
        {
            Name = name,
            Text = text,
            TextAlign = ContentAlignment.MiddleLeft,
            Font = new Font(baseFont, FontStyle.Bold),
            ForeColor = TextColor,
            Location = new Point(x, y),
            Size = new Size(width, height)
        };
    }

    private GroupBox CreateSection(string name, string title, Point location, Size size) => new()
    {
        Name = name,
        Text = title,
        Location = location,
        Size = size,
        Font = new Font(Font ?? Control.DefaultFont, FontStyle.Bold),
        ForeColor = TextColor,
        BackColor = Color.White
    };

    private static void StyleTextInput(TextBox textBox)
    {
        textBox.BorderStyle = BorderStyle.FixedSingle;
        textBox.BackColor = FieldColor;
        textBox.ForeColor = TextColor;
    }

    private static void StyleCombo(ComboBox comboBox)
    {
        comboBox.FlatStyle = FlatStyle.Flat;
        comboBox.BackColor = FieldColor;
        comboBox.ForeColor = TextColor;
    }

    private static void StylePrimaryButton(Button button)
    {
        var baseFont = SystemFonts.MessageBoxFont ?? Control.DefaultFont;
        button.FlatStyle = FlatStyle.Flat;
        button.FlatAppearance.BorderColor = AccentDarkColor;
        button.BackColor = AccentColor;
        button.ForeColor = Color.White;
        button.Font = new Font(baseFont, FontStyle.Bold);
        button.Padding = new Padding(8, 3, 8, 3);
    }

    private static void StyleSecondaryButton(Button button)
    {
        var baseFont = SystemFonts.MessageBoxFont ?? Control.DefaultFont;
        button.FlatStyle = FlatStyle.Flat;
        button.FlatAppearance.BorderColor = Color.FromArgb(156, 175, 185);
        button.BackColor = Color.White;
        button.ForeColor = TextColor;
        button.Font = new Font(baseFont, FontStyle.Bold);
        button.Padding = new Padding(8, 3, 8, 3);
    }

    private void NewReport()
    {
        _currentReportId = 0;
        _reportNumberBox.Text = $"SR-{DateTime.Now:yyyyMMdd-HHmm}";
        _reportDatePicker.Value = DateTime.Today;
        _typeBox.SelectedItem = ReportType.Normal;
        _companyBox.Clear();
        _contactBox.Clear();
        _addressBox.Clear();
        _phoneBox.Clear();
        _modelBox.Clear();
        _doneBox.Checked = false;
        _noteBox.Clear();
        _engineerBox.Clear();
        _directorBox.Clear();
        _commentBox.Clear();
        _items.Clear();
        for (var i = 1; i <= 5; i++)
        {
            _items.Add(new ServiceReportItem { ItemNumber = i, AddedDate = DateTime.Today });
        }
        SetStatus("Ready for a new service report.");
    }

    private void SaveReport()
    {
        var report = ReadReportFromForm();
        _currentReportId = _repository.Save(report);
        RefreshReportList();
        SetStatus($"Saved report {report.ReportNumber}.");
    }

    private void ExportExcel()
    {
        var report = EnsureSavedReport();
        if (report is null)
        {
            return;
        }

        using var dialog = new SaveFileDialog
        {
            Filter = "Excel workbook (*.xlsx)|*.xlsx",
            FileName = SafeFileName(report.ReportNumber, ".xlsx")
        };
        if (dialog.ShowDialog(this) == DialogResult.OK)
        {
            ExcelReportExporter.Export(report, dialog.FileName);
            SetStatus($"Exported Excel report to {dialog.FileName}.");
        }
    }

    private void ExportPdf()
    {
        var report = EnsureSavedReport();
        if (report is null)
        {
            return;
        }

        using var dialog = new SaveFileDialog
        {
            Filter = "PDF document (*.pdf)|*.pdf",
            FileName = SafeFileName(report.ReportNumber, ".pdf")
        };
        if (dialog.ShowDialog(this) == DialogResult.OK)
        {
            PdfReportExporter.Export(report, dialog.FileName);
            SetStatus($"Exported PDF report to {dialog.FileName}.");
        }
    }

    private ServiceReport? EnsureSavedReport()
    {
        if (string.IsNullOrWhiteSpace(_companyBox.Text))
        {
            MessageBox.Show(this, "Please enter a company before exporting.", "Missing company", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return null;
        }

        var report = ReadReportFromForm();
        _currentReportId = _repository.Save(report);
        RefreshReportList();
        return report;
    }

    private ServiceReport ReadReportFromForm()
    {
        _itemsGrid.EndEdit();
        return new ServiceReport
        {
            Id = _currentReportId,
            ReportNumber = _reportNumberBox.Text,
            ReportDate = _reportDatePicker.Value.Date,
            Type = (ReportType)_typeBox.SelectedItem!,
            Company = _companyBox.Text,
            ContactName = _contactBox.Text,
            Address = _addressBox.Text,
            Phone = _phoneBox.Text,
            ModelNumber = _modelBox.Text,
            IsDone = _doneBox.Checked,
            Note = _noteBox.Text,
            ServiceEngineer = _engineerBox.Text,
            Director = _directorBox.Text,
            Comment = _commentBox.Text,
            Items = _items.ToList()
        };
    }

    private void LoadSelectedReport()
    {
        if (_reportList.CurrentRow?.DataBoundItem is not ServiceReport selected)
        {
            return;
        }

        var report = _repository.Get(selected.Id);
        if (report is null)
        {
            return;
        }

        _currentReportId = report.Id;
        _reportNumberBox.Text = report.ReportNumber;
        _reportDatePicker.Value = report.ReportDate;
        _typeBox.SelectedItem = report.Type;
        _companyBox.Text = report.Company;
        _contactBox.Text = report.ContactName;
        _addressBox.Text = report.Address;
        _phoneBox.Text = report.Phone;
        _modelBox.Text = report.ModelNumber;
        _doneBox.Checked = report.IsDone;
        _noteBox.Text = report.Note;
        _engineerBox.Text = report.ServiceEngineer;
        _directorBox.Text = report.Director;
        _commentBox.Text = report.Comment;
        _items.Clear();
        foreach (var item in report.Items)
        {
            _items.Add(item);
        }
        SetStatus($"Loaded report {report.ReportNumber}.");
    }

    private void DeleteSelectedReport()
    {
        if (_reportList.CurrentRow?.DataBoundItem is not ServiceReport selected)
        {
            return;
        }

        var result = MessageBox.Show(this, $"Delete report {selected.ReportNumber}?", "Confirm delete", MessageBoxButtons.YesNo, MessageBoxIcon.Warning);
        if (result != DialogResult.Yes)
        {
            return;
        }

        _repository.Delete(selected.Id);
        RefreshReportList();
        NewReport();
    }

    private void RefreshReportList()
    {
        _reportListSource.DataSource = _repository.Search(_searchBox.Text);
    }

    private void SetStatus(string message) => _statusLabel.Text = $"{message}  Database: {_repository.DatabasePath}";

    private static string SafeFileName(string reportNumber, string extension)
    {
        var invalid = Path.GetInvalidFileNameChars();
        var cleaned = new string(reportNumber.Select(ch => invalid.Contains(ch) ? '-' : ch).ToArray());
        return string.IsNullOrWhiteSpace(cleaned) ? $"service-report{extension}" : $"{cleaned}{extension}";
    }
}
