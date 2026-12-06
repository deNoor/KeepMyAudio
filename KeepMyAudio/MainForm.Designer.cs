namespace KeepMyAudio;

partial class MainForm
{
    protected override void Dispose(bool disposing)
    {
        if (disposing && (_components != null))
        {
            _components.Dispose();
        }
        base.Dispose(disposing);
    }

    #region Windows Form Designer generated code

    /// <summary>
    ///  Required method for Designer support - do not modify
    ///  the contents of this method with the code editor.
    /// </summary>
    private void InitializeComponent()
    {
        _components = new System.ComponentModel.Container();
        _gridBorderPanel = new Panel();
        _outputDevicesGrid = new DataGridView();
        _shortcutPanel = new FlowLayoutPanel();
        _shortcutStatusSeparator = new Panel();
        _createShortcutsButton = new Button();
        _shortcutPrefixLabel = new Label();
        _shortcutPrefixTextBox = new TextBox();
        _statusLabel = new Label();
        _outputDevicesGrid.AllowUserToAddRows = false;
        _outputDevicesGrid.AllowUserToDeleteRows = false;
        _outputDevicesGrid.AllowUserToResizeColumns = false;
        _outputDevicesGrid.AllowUserToResizeRows = false;
        _outputDevicesGrid.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.None;
        _outputDevicesGrid.BorderStyle = BorderStyle.None;
        _outputDevicesGrid.ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.DisableResizing;
        _outputDevicesGrid.EnableHeadersVisualStyles = false;
        _outputDevicesGrid.ColumnHeadersDefaultCellStyle.BackColor = SystemColors.Control;
        _outputDevicesGrid.ColumnHeadersDefaultCellStyle.ForeColor = SystemColors.ControlText;
        _outputDevicesGrid.ColumnHeadersDefaultCellStyle.SelectionBackColor = SystemColors.Control;
        _outputDevicesGrid.ColumnHeadersDefaultCellStyle.SelectionForeColor = SystemColors.ControlText;
        _outputDevicesGrid.DefaultCellStyle.SelectionBackColor = SystemColors.Window;
        _outputDevicesGrid.DefaultCellStyle.SelectionForeColor = SystemColors.WindowText;
        _outputDevicesGrid.Columns.Add(new DataGridViewTextBoxColumn
        {
            Name = "FriendlyName",
            HeaderText = "Output device",
            ReadOnly = true,
            SortMode = DataGridViewColumnSortMode.NotSortable,
        });
        _outputDevicesGrid.Columns.Add(new DataGridViewTextBoxColumn
        {
            Name = "DeviceDescription",
            HeaderText = "Name",
            ReadOnly = true,
            SortMode = DataGridViewColumnSortMode.NotSortable,
        });
        var setDefaultButtonColumn = new DataGridViewButtonColumn
        {
            Name = "SetDefault",
            HeaderText = "Default",
            CellTemplate = new DefaultButtonCell(),
            FlatStyle = FlatStyle.Flat,
            UseColumnTextForButtonValue = false,
        };
        setDefaultButtonColumn.CellTemplate.Style.BackColor = SystemColors.Control;
        setDefaultButtonColumn.CellTemplate.Style.SelectionBackColor = SystemColors.Control;
        _outputDevicesGrid.Columns.Add(setDefaultButtonColumn);
        _outputDevicesGrid.Dock = DockStyle.Fill;
        _outputDevicesGrid.RowHeadersVisible = false;
        _outputDevicesGrid.SelectionMode = DataGridViewSelectionMode.CellSelect;
        _outputDevicesGrid.CellContentClick += OutputDevicesGrid_CellContentClick;
        _shortcutPanel.Dock = DockStyle.Bottom;
        _shortcutPanel.FlowDirection = FlowDirection.LeftToRight;
        _shortcutPanel.Height = 40;
        _shortcutPanel.Padding = new Padding(4, 6, 0, 6);
        _shortcutPanel.WrapContents = false;
        _createShortcutsButton.AutoSize = true;
        _createShortcutsButton.FlatStyle = FlatStyle.Flat;
        _createShortcutsButton.TabStop = false;
        _createShortcutsButton.Margin = new Padding(0, 0, 0, 0);
        _createShortcutsButton.Text = "Create shortcuts";
        _createShortcutsButton.Click += CreateShortcutsButton_Click;
        _shortcutPrefixLabel.AutoSize = true;
        _shortcutPrefixLabel.Margin = new Padding(4, 6, 6, 0);
        _shortcutPrefixLabel.Text = "with prefix";
        _shortcutPrefixLabel.Click += FocusOutputDevicesGrid;
        _shortcutPrefixTextBox.Text = "all";
        _shortcutPrefixTextBox.AutoSize = false;
        _shortcutPrefixTextBox.Height = _createShortcutsButton.PreferredSize.Height;
        _shortcutPrefixTextBox.Margin = new Padding(0, 0, 0, 0);
        _shortcutPrefixTextBox.BorderStyle = BorderStyle.FixedSingle;
        _shortcutPrefixTextBox.Width = 160;
        _shortcutPanel.Controls.Add(_createShortcutsButton);
        _shortcutPanel.Controls.Add(_shortcutPrefixLabel);
        _shortcutPanel.Controls.Add(_shortcutPrefixTextBox);
        _shortcutPanel.Click += FocusOutputDevicesGrid;
        _shortcutStatusSeparator.BackColor = SystemColors.ControlDark;
        _shortcutStatusSeparator.Dock = DockStyle.Bottom;
        _shortcutStatusSeparator.Height = 1;
        _shortcutStatusSeparator.Click += FocusOutputDevicesGrid;
        _gridBorderPanel.BackColor = SystemColors.ControlDark;
        _gridBorderPanel.Dock = DockStyle.Fill;
        _gridBorderPanel.Padding = new Padding(1);
        _gridBorderPanel.Controls.Add(_outputDevicesGrid);
        _gridBorderPanel.Click += FocusOutputDevicesGrid;
        _statusLabel.Dock = DockStyle.Bottom;
        _statusLabel.Height = 28;
        _statusLabel.Padding = new Padding(8, 0, 0, 0);
        _statusLabel.TextAlign = ContentAlignment.MiddleLeft;
        _statusLabel.Click += FocusOutputDevicesGrid;
        Controls.Add(_gridBorderPanel);
        Controls.Add(_shortcutPanel);
        Controls.Add(_shortcutStatusSeparator);
        Controls.Add(_statusLabel);
        Load += MainForm_Load;
        AutoScaleMode = AutoScaleMode.Font;
        ClientSize = new Size(760, 400);
        FormBorderStyle = FormBorderStyle.FixedSingle;
        MaximizeBox = false;
        StartPosition = FormStartPosition.CenterScreen;
        Text = "KeepMyAudio";
    }

    #endregion

    private System.ComponentModel.IContainer _components = null;
    private Panel _gridBorderPanel = null!;
    private DataGridView _outputDevicesGrid = null!;
    private FlowLayoutPanel _shortcutPanel = null!;
    private Panel _shortcutStatusSeparator = null!;
    private Button _createShortcutsButton = null!;
    private Label _shortcutPrefixLabel = null!;
    private TextBox _shortcutPrefixTextBox = null!;
    private Label _statusLabel = null!;
}
