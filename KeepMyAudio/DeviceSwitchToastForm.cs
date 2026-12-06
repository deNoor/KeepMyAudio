namespace KeepMyAudio;

internal sealed class DeviceSwitchToastForm : Form
{
    private const int ScreenMargin = 20;
    private const int AutoCloseDelayMilliseconds = 1500;
    private const int WsExNoActivate = 0x08000000;
    private const int WsExToolWindow = 0x00000080;

    private readonly System.Windows.Forms.Timer _closeTimer;
    private readonly Font _toastFont;

    public DeviceSwitchToastForm(string deviceDescription)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(deviceDescription);

        SetStyle(
            ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer,
            true
        );

        FormBorderStyle = FormBorderStyle.None;
        ShowInTaskbar = false;
        StartPosition = FormStartPosition.Manual;
        TopMost = true;
        Padding = new Padding(12);
        BackColor = Color.Black;
        ForeColor = Color.FromArgb(204, 204, 204);
        Opacity = 0.85;
        _toastFont = new Font("Tahoma", 26.25F, FontStyle.Regular, GraphicsUnit.Point);

        var workingArea = Screen.FromPoint(Cursor.Position).WorkingArea;
        var maximumTextSize = new Size(
            Math.Max(1, workingArea.Width - 2 * ScreenMargin - Padding.Horizontal),
            Math.Max(1, workingArea.Height - 2 * ScreenMargin - Padding.Vertical)
        );
        var textSize = TextRenderer.MeasureText(
            deviceDescription,
            _toastFont,
            maximumTextSize,
            TextFormatFlags.WordBreak
        );

        Controls.Add(
            new Label
            {
                AutoSize = false,
                BackColor = Color.Transparent,
                Dock = DockStyle.Fill,
                ForeColor = ForeColor,
                Font = _toastFont,
                Margin = Padding.Empty,
                Text = deviceDescription,
                TextAlign = ContentAlignment.MiddleCenter,
                UseMnemonic = false,
            }
        );
        ClientSize = new Size(
            textSize.Width + Padding.Horizontal,
            textSize.Height + Padding.Vertical
        );

        _closeTimer = new System.Windows.Forms.Timer { Interval = AutoCloseDelayMilliseconds };
        _closeTimer.Tick += CloseTimer_Tick;
        FormClosed += (_, _) =>
        {
            _closeTimer.Dispose();
            _toastFont.Dispose();
        };
    }

    protected override bool ShowWithoutActivation => true;

    protected override CreateParams CreateParams
    {
        get
        {
            var createParams = base.CreateParams;
            createParams.ExStyle |= WsExNoActivate | WsExToolWindow;
            return createParams;
        }
    }

    protected override void OnLoad(EventArgs e)
    {
        base.OnLoad(e);

        var workingArea = Screen.FromPoint(Cursor.Position).WorkingArea;
        var bottomMargin = Math.Max(ScreenMargin, workingArea.Height / 20);
        Location = new Point(
            Math.Max(
                workingArea.Left + ScreenMargin,
                workingArea.Left + (workingArea.Width - Width) / 2
            ),
            Math.Max(workingArea.Top + ScreenMargin, workingArea.Bottom - Height - bottomMargin)
        );
    }

    protected override void OnShown(EventArgs e)
    {
        base.OnShown(e);
        _closeTimer.Start();
    }

    private void CloseTimer_Tick(object? sender, EventArgs e)
    {
        _closeTimer.Stop();
        Close();
    }
}
