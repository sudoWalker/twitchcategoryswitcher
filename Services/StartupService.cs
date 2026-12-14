using Microsoft.Win32;

namespace TwitchCategorySwitcher.Services;

public static class StartupService
{
    private const string RunKey = @"Software\Microsoft\Windows\CurrentVersion\Run";
    private const string EntryName = "TwitchCategorySwitcher";

    public static void SetEnabled(bool enabled)
    {
        using var key = Registry.CurrentUser.CreateSubKey(RunKey, writable: true)
            ?? throw new InvalidOperationException("Windows startup settings are unavailable.");
        if (enabled)
        {
            var executable = Environment.ProcessPath
                ?? throw new InvalidOperationException("Application path is unavailable.");
            key.SetValue(EntryName, $"\"{executable}\"");
        }
        else
        {
            key.DeleteValue(EntryName, throwOnMissingValue: false);
        }
    }
}
