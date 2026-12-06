using System.Runtime.InteropServices;

namespace KeepMyAudio;

internal static class Program
{
    [STAThread]
    private static int Main(string[] args)
    {
        ApplicationConfiguration.Initialize();
        Application.SetColorMode(SystemColorMode.System);
        Application.SetDefaultVisualStylesMode(VisualStylesMode.Latest);

        if (args.Length > 0)
        {
            if (TrySetDefaultOutputDevice(args, out var errorMessage))
            {
                Application.Run(new DeviceSwitchToastForm(args[1]));
                return 0;
            }

            ShowError(errorMessage);
            return 1;
        }

        Application.Run(new MainForm());
        return 0;
    }

    private static bool TrySetDefaultOutputDevice(string[] args, out string errorMessage)
    {
        if (args.Length != 2 || args[0] != "--defout" || string.IsNullOrWhiteSpace(args[1]))
        {
            errorMessage = $"Usage: {nameof(KeepMyAudio)}.exe --defout \"DeviceDescription\"";
            return false;
        }

        try
        {
            var matches = AudioOutputDevice
                .GetDevices()
                .Where(device =>
                    string.Equals(
                        device.DeviceDescription,
                        args[1],
                        StringComparison.OrdinalIgnoreCase
                    )
                )
                .ToList();

            if (matches.Count == 0)
            {
                errorMessage = $"No active output device has the description \"{args[1]}\".";
                return false;
            }

            if (matches.Count > 1)
            {
                errorMessage =
                    $"More than one active output device has the description \"{args[1]}\".";
                return false;
            }

            matches[0].SetDefault();
            errorMessage = string.Empty;
            return true;
        }
        catch (COMException exception)
        {
            errorMessage =
                $"Could not set the default output device."
                + $"{Environment.NewLine}"
                + $"{Environment.NewLine}"
                + $"{exception.Message}";
            return false;
        }
    }

    private static void ShowError(string message) =>
        MessageBox.Show(message, "KeepMyAudio", MessageBoxButtons.OK, MessageBoxIcon.Error);
}
