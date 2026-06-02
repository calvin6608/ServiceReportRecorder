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
        var root = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 2,
            RowCount = 1,
            Padding = new Padding(12),
            BackColor = BackColor
        };
        root.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 340));
        root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        Controls.Add(root);

        root.Controls.Add(BuildReportBrowser(), 0, 0);
        root.Controls.Add(BuildEditor(), 1, 0);

        _statusStrip.Items.Add(_statusLabel);
        Controls.Add(_statusStrip);
    }

    private Control BuildReportBrowser()
    {
        var panel = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            RowCount = 4,
            ColumnCount = 1,
            Padding = new Padding(12),
            BackColor = PanelColor
        };
        panel.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        panel.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        panel.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        panel.RowStyles.Add(new RowStyle(SizeType.AutoSize));

        var title = new Label
        {
            Text = "Saved Reports",
            Font = new Font(Font.FontFamily, 13F, FontStyle.Bold),
            ForeColor = TextColor,
            AutoSize = true,
            Padding = new Padding(0, 0, 0, 8)
        };
        panel.Controls.Add(title, 0, 0);

        var searchPanel = new TableLayoutPanel { Dock = DockStyle.Top, ColumnCount = 2, AutoSize = true, Margin = new Padding(0, 0, 0, 10) };
        searchPanel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        searchPanel.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        _searchBox.PlaceholderText = "Search company, report no., model...";
        _searchBox.Dock = DockStyle.Fill;
        StyleTextInput(_searchBox);
        var searchButton = new Button { Text = "Search", AutoSize = true };
        StyleSecondaryButton(searchButton);
        searchButton.Click += (_, _) => RefreshReportList();
        searchPanel.Controls.Add(_searchBox, 0, 0);
        searchPanel.Controls.Add(searchButton, 1, 0);
        panel.Controls.Add(searchPanel, 0, 1);

        _reportList.Dock = DockStyle.Fill;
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
        panel.Controls.Add(_reportList, 0, 2);

        var browserButtons = new FlowLayoutPanel { Dock = DockStyle.Fill, AutoSize = true, FlowDirection = FlowDirection.LeftToRight, Padding = new Padding(0, 10, 0, 0) };
        var loadButton = new Button { Text = "Load", AutoSize = true };
        var newButton = new Button { Text = "New", AutoSize = true };
        var deleteButton = new Button { Text = "Delete", AutoSize = true };
        StyleSecondaryButton(loadButton);
        StylePrimaryButton(newButton);
        StyleSecondaryButton(deleteButton);
        loadButton.Click += (_, _) => LoadSelectedReport();
        newButton.Click += (_, _) => NewReport();
        deleteButton.Click += (_, _) => DeleteSelectedReport();
        browserButtons.Controls.AddRange([loadButton, newButton, deleteButton]);
        panel.Controls.Add(browserButtons, 0, 3);

        return panel;
    }

    private Control BuildEditor()
    {
        var panel = new TableLayoutPanel { Dock = DockStyle.Fill, RowCount = 5, ColumnCount = 1, BackColor = Color.White, Padding = new Padding(14) };
        panel.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        panel.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        panel.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        panel.RowStyles.Add(new RowStyle(SizeType.Absolute, 125));
        panel.RowStyles.Add(new RowStyle(SizeType.AutoSize));

        var headerPanel = new TableLayoutPanel
        {
            Dock = DockStyle.Top,
            ColumnCount = 2,
            RowCount = 1,
            AutoSize = true,
            Margin = new Padding(0, 0, 0, 10)
        };
        headerPanel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        headerPanel.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));

        var header = new Label
        {
            Text = "Service Report",
            Font = new Font(Font.FontFamily, 18, FontStyle.Bold),
            ForeColor = TextColor,
            AutoSize = true,
            Padding = new Padding(0, 0, 0, 4)
        };
        var subheader = new Label
        {
            Text = "Customer details, equipment, service work, and approval in one workspace.",
            AutoSize = true,
            ForeColor = MutedColor,
            Dock = DockStyle.Top
        };
        var headerText = new FlowLayoutPanel { AutoSize = true, FlowDirection = FlowDirection.TopDown, WrapContents = false };
        headerText.Controls.AddRange([header, subheader]);

        var statusBadge = new Label
        {
            Text = "OPEN",
            AutoSize = true,
            BackColor = Color.FromArgb(232, 243, 245),
            ForeColor = AccentDarkColor,
            Font = new Font(Font, FontStyle.Bold),
            Padding = new Padding(12, 7, 12, 7),
            Margin = new Padding(0, 4, 0, 0)
        };
        headerPanel.Controls.Add(headerText, 0, 0);
        headerPanel.Controls.Add(statusBadge, 1, 0);
        panel.Controls.Add(headerPanel, 0, 0);

        panel.Controls.Add(BuildDetailsGrid(), 0, 1);
        panel.Controls.Add(BuildItemsGrid(), 0, 2);
        panel.Controls.Add(BuildSummaryGrid(), 0, 3);
        panel.Controls.Add(BuildActionButtons(), 0, 4);

        return panel;
    }

    private Control BuildDetailsGrid()
    {
        var container = CreateSection("Customer And Equipment");
        var grid = new TableLayoutPanel { Dock = DockStyle.Top, ColumnCount = 6, AutoSize = true, Padding = new Padding(10, 14, 10, 10), Font = Font };
        grid.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 95));
        grid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 28));
        grid.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 85));
        grid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 24));
        grid.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 85));
        grid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 24));

        _typeBox.DropDownStyle = ComboBoxStyle.DropDownList;
        _typeBox.DataSource = Enum.GetValues<ReportType>();
        _reportDatePicker.Format = DateTimePickerFormat.Custom;
        _reportDatePicker.CustomFormat = "yyyy-MM-dd";
        StyleTextInput(_reportNumberBox);
        StyleTextInput(_companyBox);
        StyleTextInput(_contactBox);
        StyleTextInput(_addressBox);
        StyleTextInput(_phoneBox);
        StyleTextInput(_modelBox);
        StyleCombo(_typeBox);

        AddRow(grid, 0, "Report No.", _reportNumberBox, "Date", _reportDatePicker, "Type", _typeBox);
        AddRow(grid, 1, "Company", _companyBox, "Contact", _contactBox, "Phone", _phoneBox);
        AddWideRow(grid, 2, "Address", _addressBox);
        AddRow(grid, 3, "Model No.", _modelBox, string.Empty, new Label(), string.Empty, new Label());
        container.Controls.Add(grid);
        return container;
    }

    private Control BuildItemsGrid()
    {
        var container = CreateSection("Service Work Items");
        _itemsGrid.Dock = DockStyle.Fill;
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

    private Control BuildSummaryGrid()
    {
        var container = CreateSection("Result And Approval");
        var grid = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 6, RowCount = 2, Padding = new Padding(10, 14, 10, 10), Font = Font };
        grid.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 95));
        grid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 22));
        grid.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 85));
        grid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 22));
        grid.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 85));
        grid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 56));
        grid.RowStyles.Add(new RowStyle(SizeType.Percent, 45));
        grid.RowStyles.Add(new RowStyle(SizeType.Percent, 55));

        _noteBox.Multiline = true;
        _commentBox.Multiline = true;
        StyleTextInput(_noteBox);
        StyleTextInput(_engineerBox);
        StyleTextInput(_directorBox);
        StyleTextInput(_commentBox);
        _doneBox.Text = "Completed";
        _doneBox.ForeColor = TextColor;
        AddControl(grid, LabelFor("Done"), 0, 0);
        AddControl(grid, _doneBox, 1, 0);
        AddControl(grid, LabelFor("Note"), 2, 0);
        grid.Controls.Add(_noteBox, 3, 0);
        grid.SetColumnSpan(_noteBox, 3);
        _noteBox.Dock = DockStyle.Fill;

        AddControl(grid, LabelFor("Engineer"), 0, 1);
        AddControl(grid, _engineerBox, 1, 1);
        AddControl(grid, LabelFor("Director"), 2, 1);
        AddControl(grid, _directorBox, 3, 1);
        AddControl(grid, LabelFor("Comment"), 4, 1);
        AddControl(grid, _commentBox, 5, 1);
        container.Controls.Add(grid);
        return container;
    }

    private Control BuildActionButtons()
    {
        var buttons = new FlowLayoutPanel { Dock = DockStyle.Fill, AutoSize = true, FlowDirection = FlowDirection.RightToLeft, Padding = new Padding(0, 12, 0, 0) };
        var exportPdfButton = new Button { Text = "Export PDF", AutoSize = true };
        var exportExcelButton = new Button { Text = "Export Excel", AutoSize = true };
        var saveButton = new Button { Text = "Save", AutoSize = true };
        StyleSecondaryButton(exportPdfButton);
        StyleSecondaryButton(exportExcelButton);
        StylePrimaryButton(saveButton);
        exportPdfButton.Click += (_, _) => ExportPdf();
        exportExcelButton.Click += (_, _) => ExportExcel();
        saveButton.Click += (_, _) => SaveReport();
        buttons.Controls.AddRange([exportPdfButton, exportExcelButton, saveButton]);
        return buttons;
    }

    private void AddRow(TableLayoutPanel grid, int row, string label1, Control control1, string label2, Control control2, string label3, Control control3)
    {
        grid.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        AddControl(grid, LabelFor(label1), 0, row);
        AddControl(grid, control1, 1, row);
        AddControl(grid, LabelFor(label2), 2, row);
        AddControl(grid, control2, 3, row);
        AddControl(grid, LabelFor(label3), 4, row);
        AddControl(grid, control3, 5, row);
    }

    private void AddWideRow(TableLayoutPanel grid, int row, string label, Control control)
    {
        grid.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        AddControl(grid, LabelFor(label), 0, row);
        grid.Controls.Add(control, 1, row);
        grid.SetColumnSpan(control, 5);
        control.Dock = DockStyle.Fill;
        control.Margin = new Padding(3, 3, 3, 8);
    }

    private static Label LabelFor(string text)
    {
        var baseFont = SystemFonts.MessageBoxFont ?? Control.DefaultFont;
        return new Label
        {
            Text = text,
            Dock = DockStyle.Fill,
            TextAlign = ContentAlignment.MiddleLeft,
            Font = new Font(baseFont, FontStyle.Bold),
            ForeColor = TextColor,
            Margin = new Padding(3, 3, 3, 8)
        };
    }

    private static void AddControl(TableLayoutPanel grid, Control control, int column, int row)
    {
        grid.Controls.Add(control, column, row);
        control.Dock = DockStyle.Fill;
        control.Margin = new Padding(3, 3, 3, 8);
    }

    private GroupBox CreateSection(string title) => new()
    {
        Dock = DockStyle.Fill,
        Text = title,
        Font = new Font(Font ?? Control.DefaultFont, FontStyle.Bold),
        ForeColor = TextColor,
        Padding = new Padding(8),
        Margin = new Padding(0, 0, 0, 12)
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
