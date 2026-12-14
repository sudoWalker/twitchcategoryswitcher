using Microsoft.Win32;
using TwitchCategorySwitcher.Interfaces;

namespace TwitchCategorySwitcher.Services;

public sealed class ExecutablePicker : IExecutablePicker
{
    public string? PickExecutable()
    {
        var dialog = new Microsoft.Win32.OpenFileDialog
        {
            Title = "Select a game executable",
            Filter = "Executables (*.exe)|*.exe",
            CheckFileExists = true,
            Multiselect = false
        };
        return dialog.ShowDialog() == true ? dialog.FileName : null;
    }
}
