using System.Runtime.InteropServices;
using System.Text;
using Windows.Win32.Foundation;
using Windows.Win32.System.Com;
using Windows.Win32.UI.Shell;

namespace KeepMyAudio;

internal sealed class DeviceShortcutManager(string? shortcutNamePrefix = null)
{
    private readonly string _shortcutNamePrefix = shortcutNamePrefix ?? string.Empty;

    public void CreateShortcuts(IEnumerable<string> deviceDescriptions)
    {
        ArgumentNullException.ThrowIfNull(deviceDescriptions);

        var executablePath = Environment.ProcessPath
            ?? throw new InvalidOperationException("Could not determine the executable path.");
        var executableDirectory = Path.GetDirectoryName(executablePath)
            ?? throw new InvalidOperationException("Could not determine the executable directory.");

        var descriptions = deviceDescriptions.ToArray();
        if (descriptions.Length == 0)
        {
            return;
        }

        foreach (
            var existingShortcutPath in Directory.EnumerateFiles(
                executableDirectory,
                "*.lnk",
                SearchOption.TopDirectoryOnly
            )
        )
        {
            File.Delete(existingShortcutPath);
        }

        foreach (var deviceDescription in descriptions)
        {
            var shortcutName = GetShortcutName($"{_shortcutNamePrefix}{deviceDescription}");
            var shortcutPath = Path.Combine(executableDirectory, $"{shortcutName}.lnk");
            CreateShortcut(shortcutPath, executablePath, executableDirectory, deviceDescription);
        }
    }

    private static void CreateShortcut(
        string shortcutPath,
        string executablePath,
        string workingDirectory,
        string deviceDescription
    )
    {
        var shellLink = (IShellLinkW?)Activator.CreateInstance<ShellLink>()
            ?? throw new InvalidOperationException("Could not create a Windows shortcut.");

        try
        {
            SetWideString(shellLink.SetPath, executablePath);
            SetWideString(
                shellLink.SetArguments,
                $"--defout {QuoteArgument(deviceDescription)}"
            );
            SetWideString(shellLink.SetWorkingDirectory, workingDirectory);

            SaveShortcut(shellLink, shortcutPath);
        }
        finally
        {
            Marshal.ReleaseComObject(shellLink);
        }
    }

    private static unsafe void SetWideString(Action<PCWSTR> setter, string value)
    {
        fixed (char* valuePointer = value)
        {
            setter((PCWSTR)valuePointer);
        }
    }

    private static unsafe void SaveShortcut(IShellLinkW shellLink, string shortcutPath)
    {
        fixed (char* shortcutPathPointer = shortcutPath)
        {
            ((IPersistFile)shellLink).Save((PCWSTR)shortcutPathPointer, true);
        }
    }

    private static string GetShortcutName(string deviceDescription)
    {
        var invalidCharacters = Path.GetInvalidFileNameChars().Append(' ').ToHashSet();
        return new string([
            .. deviceDescription.Select(character =>
                invalidCharacters.Contains(character) ? '_' : character
            ).Select(char.ToLower),
        ]);
    }

    private static string QuoteArgument(string argument)
    {
        var quoted = new StringBuilder(argument.Length + 2).Append('"');
        var backslashes = 0;

        foreach (var character in argument)
        {
            if (character == '\\')
            {
                backslashes++;
                continue;
            }

            if (character == '"')
            {
                quoted.Append('\\', backslashes * 2 + 1).Append('"');
            }
            else
            {
                quoted.Append('\\', backslashes).Append(character);
            }

            backslashes = 0;
        }

        return quoted.Append('\\', backslashes * 2).Append('"').ToString();
    }

}
