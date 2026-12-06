using System.Runtime.InteropServices;
using System.Security;

namespace KeepMyAudio;

public partial class MainForm : Form
{
    private AudioDeviceChangeTracker? _audioDeviceChangeTracker;
    private bool _isCreatingShortcuts;

    public MainForm()
    {
        InitializeComponent();
        Opacity = 0;
        ShowInTaskbar = false;
    }

    private async void MainForm_Load(object? sender, EventArgs e)
    {
        COMException? trackerError = null;
        try
        {
            _audioDeviceChangeTracker = new AudioDeviceChangeTracker();
            _audioDeviceChangeTracker.DevicesChanged += AudioDeviceChangeTracker_DevicesChanged;
            _audioDeviceChangeTracker.RefreshFailed += AudioDeviceChangeTracker_RefreshFailed;
        }
        catch (COMException exception)
        {
            trackerError = exception;
        }

        COMException? loadError = null;
        try
        {
            await LoadOutputDevicesAsync("Loading output devices...");
        }
        catch (COMException exception)
        {
            loadError = exception;
        }

        CenterToScreen();
        ShowInTaskbar = true;
        Opacity = 1;

        if (loadError is not null)
        {
            ShowAudioDeviceError("Could not list output devices.", loadError);
        }

        if (trackerError is not null)
        {
            ShowAudioDeviceError("Could not monitor audio device changes.", trackerError);
        }
    }

    protected override void OnFormClosed(FormClosedEventArgs e)
    {
        try
        {
            _audioDeviceChangeTracker?.Dispose();
        }
        catch (COMException exception)
        {
            MessageBox.Show(
                exception.Message,
                "Could not stop audio device monitoring",
                MessageBoxButtons.OK,
                MessageBoxIcon.Error
            );
        }
        finally
        {
            _audioDeviceChangeTracker = null;
            base.OnFormClosed(e);
        }
    }

    private async void OutputDevicesGrid_CellContentClick(
        object? sender,
        DataGridViewCellEventArgs e
    )
    {
        if (
            e.RowIndex < 0
            || e.ColumnIndex < 0
            || _outputDevicesGrid.Columns[e.ColumnIndex].Name != "SetDefault"
            || _outputDevicesGrid.Rows[e.RowIndex].Tag is not AudioOutputDevice device
            || device.IsDefault
        )
        {
            return;
        }

        var restoreGridFocus = _outputDevicesGrid.ContainsFocus;
        _outputDevicesGrid.Enabled = false;
        try
        {
            _statusLabel.Text = "Setting default output device...";
            COMException? setDefaultError = null;

            try
            {
                await Task.Run(device.SetDefault);
            }
            catch (COMException exception)
            {
                setDefaultError = exception;
            }

            if (IsDisposed)
            {
                return;
            }

            try
            {
                await LoadOutputDevicesAsync("Refreshing output devices...");
            }
            catch (COMException exception)
            {
                ShowAudioDeviceError("Could not refresh output devices.", exception);
                return;
            }

            if (!IsDisposed && setDefaultError is not null)
            {
                ShowAudioDeviceError("Could not set the default output device.", setDefaultError);
            }
        }
        finally
        {
            if (!IsDisposed)
            {
                _outputDevicesGrid.Enabled = true;
                if (restoreGridFocus)
                {
                    _outputDevicesGrid.Focus();
                }
            }
        }
    }

    private async void CreateShortcutsButton_Click(object? sender, EventArgs e)
    {
        var deviceDescriptions = _outputDevicesGrid.Rows
            .Cast<DataGridViewRow>()
            .Select(row => row.Tag)
            .OfType<AudioOutputDevice>()
            .Select(device => device.DeviceDescription)
            .ToArray();

        if (deviceDescriptions.Length == 0 || _isCreatingShortcuts)
        {
            return;
        }

        _outputDevicesGrid.Focus();
        _isCreatingShortcuts = true;
        _createShortcutsButton.Enabled = false;
        _statusLabel.Text = "Creating shortcuts...";
        ResizeToContents();

        try
        {
            var shortcutPrefix = _shortcutPrefixTextBox.Text;
            await Task.Run(() =>
                new DeviceShortcutManager(shortcutPrefix).CreateShortcuts(deviceDescriptions)
            );

            if (IsDisposed)
            {
                return;
            }

            _statusLabel.Text = $"{deviceDescriptions.Length} shortcut(s) created.";
        }
        catch (Exception exception)
            when (
                exception is COMException
                    or IOException
                    or UnauthorizedAccessException
                    or InvalidOperationException
                    or SecurityException
            )
        {
            if (IsDisposed)
            {
                return;
            }

            _statusLabel.Text = "Could not create shortcuts.";
            MessageBox.Show(
                this,
                exception.Message,
                "Shortcut creation error",
                MessageBoxButtons.OK,
                MessageBoxIcon.Error
            );
        }
        finally
        {
            if (!IsDisposed)
            {
                _isCreatingShortcuts = false;
                _createShortcutsButton.Enabled = _outputDevicesGrid.Rows.Count > 0;
                ResizeToContents();
            }
        }
    }

    private async Task LoadOutputDevicesAsync(string loadingMessage)
    {
        _statusLabel.Text = loadingMessage;
        var devices = await Task.Run(AudioOutputDevice.GetDevices);
        if (IsDisposed)
        {
            return;
        }

        DisplayOutputDevices(devices);
    }

    private void DisplayOutputDevices(IReadOnlyList<AudioOutputDevice> devices)
    {
        _outputDevicesGrid.Rows.Clear();
        foreach (var device in devices)
        {
            var rowIndex = _outputDevicesGrid.Rows.Add(
                $" {device.FriendlyName} ",
                $" {device.DeviceDescription} ",
                device.IsDefault ? "Yes" : "Set default"
            );
            var row = _outputDevicesGrid.Rows[rowIndex];
            row.Tag = device;
            row.Cells["SetDefault"].ReadOnly = device.IsDefault;
        }

        _outputDevicesGrid.ClearSelection();
        _statusLabel.Text =
            devices.Count == 0
                ? "No active output devices found."
                : $"{devices.Count} active output device(s)";
        _createShortcutsButton.Enabled = devices.Count > 0 && !_isCreatingShortcuts;
        ResizeToContents();
    }

    private void AudioDeviceChangeTracker_DevicesChanged(
        IReadOnlyList<AudioOutputDevice> devices
    ) => PostToUi(() => DisplayOutputDevices(devices));

    private void AudioDeviceChangeTracker_RefreshFailed(COMException exception) =>
        PostToUi(() =>
        {
            _statusLabel.Text = $"Could not refresh output devices: {exception.Message}";
        });

    private void FocusOutputDevicesGrid(object? sender, EventArgs e)
    {
        if (_outputDevicesGrid.Enabled)
        {
            _outputDevicesGrid.Focus();
        }
    }

    private void PostToUi(Action action)
    {
        if (IsDisposed || !IsHandleCreated)
        {
            return;
        }

        try
        {
            BeginInvoke(() =>
            {
                if (!IsDisposed)
                {
                    action();
                }
            });
        }
        catch (InvalidOperationException) when (IsDisposed || !IsHandleCreated) { }
    }

    private void ResizeToContents()
    {
        const int maxColumnWidth = 260;
        var columnsWidth = 0;

        foreach (DataGridViewColumn column in _outputDevicesGrid.Columns)
        {
            _outputDevicesGrid.AutoResizeColumn(
                column.Index,
                DataGridViewAutoSizeColumnMode.AllCells
            );
            column.Width = Math.Min(column.Width, maxColumnWidth);
            columnsWidth += column.Width;
        }

        var gridHeight =
            _outputDevicesGrid.ColumnHeadersHeight
            + _outputDevicesGrid.Rows.GetRowsHeight(DataGridViewElementStates.Visible)
            + 2;
        var statusWidth =
            TextRenderer.MeasureText(_statusLabel.Text, _statusLabel.Font).Width
            + _statusLabel.Padding.Horizontal;
        var shortcutPanelWidth =
            _shortcutPanel.Controls
                .Cast<Control>()
                .Sum(control => control.Width + control.Margin.Horizontal)
            + _shortcutPanel.Padding.Horizontal;
        ClientSize = new Size(
            Math.Max(Math.Max(columnsWidth + 3, statusWidth), shortcutPanelWidth),
            gridHeight
                + _shortcutPanel.Height
                + _shortcutStatusSeparator.Height
                + _statusLabel.Height
        );
    }

    private void ShowAudioDeviceError(string message, COMException exception)
    {
        _statusLabel.Text = message;
        MessageBox.Show(
            this,
            exception.Message,
            "Audio device error",
            MessageBoxButtons.OK,
            MessageBoxIcon.Error
        );
    }

    private sealed class DefaultButtonCell : DataGridViewButtonCell
    {
        protected override void Paint(
            Graphics graphics,
            Rectangle clipBounds,
            Rectangle cellBounds,
            int rowIndex,
            DataGridViewElementStates cellState,
            object? value,
            object? formattedValue,
            string? errorText,
            DataGridViewCellStyle cellStyle,
            DataGridViewAdvancedBorderStyle advancedBorderStyle,
            DataGridViewPaintParts paintParts
        )
        {
            const DataGridViewPaintParts buttonParts =
                DataGridViewPaintParts.ContentBackground | DataGridViewPaintParts.ContentForeground;

            if (!ReadOnly && DataGridView?.Enabled != false)
            {
                base.Paint(
                    graphics,
                    clipBounds,
                    cellBounds,
                    rowIndex,
                    cellState,
                    value,
                    formattedValue,
                    errorText,
                    cellStyle,
                    advancedBorderStyle,
                    paintParts
                );
                if ((paintParts & buttonParts) != 0)
                {
                    var enabledButtonBounds = GetButtonBounds(cellBounds);
                    if (enabledButtonBounds.Width > 0 && enabledButtonBounds.Height > 0)
                    {
                        ControlPaint.DrawBorder(
                            graphics,
                            enabledButtonBounds,
                            SystemColors.ControlDark,
                            ButtonBorderStyle.Solid
                        );
                    }
                }

                return;
            }

            base.Paint(
                graphics,
                clipBounds,
                cellBounds,
                rowIndex,
                cellState,
                value,
                formattedValue,
                errorText,
                cellStyle,
                advancedBorderStyle,
                paintParts & ~buttonParts
            );

            if ((paintParts & buttonParts) == 0)
            {
                return;
            }

            var buttonBounds = GetButtonBounds(cellBounds);
            if (buttonBounds.Width > 0 && buttonBounds.Height > 0)
            {
                var buttonColor = cellStyle.BackColor.IsEmpty
                    ? SystemColors.Control
                    : cellStyle.BackColor;
                using var backgroundBrush = new SolidBrush(buttonColor);
                graphics.FillRectangle(backgroundBrush, buttonBounds);
                ControlPaint.DrawBorder(
                    graphics,
                    buttonBounds,
                    SystemColors.ControlDark,
                    ButtonBorderStyle.Solid
                );
                TextRenderer.DrawText(
                    graphics,
                    formattedValue?.ToString() ?? string.Empty,
                    cellStyle.Font,
                    buttonBounds,
                    SystemColors.GrayText,
                    TextFormatFlags.HorizontalCenter
                        | TextFormatFlags.VerticalCenter
                        | TextFormatFlags.EndEllipsis
                        | TextFormatFlags.SingleLine
                );
            }
        }

        private static Rectangle GetButtonBounds(Rectangle cellBounds) =>
            Rectangle.FromLTRB(
                cellBounds.Left + 1,
                cellBounds.Top + 1,
                cellBounds.Right - 2,
                cellBounds.Bottom - 2
            );
    }
}
