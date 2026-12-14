using Microsoft.Win32;
using TwitchCategorySwitcher.Interfaces;

namespace TwitchCategorySwitcher.Services;

public sealed class ThumbnailPicker : IThumbnailPicker
{
    public string? PickThumbnail()
    {
        var dialog = new Microsoft.Win32.OpenFileDialog
        {
            Title = "Select a game thumbnail",
            Filter = "Image files (*.png;*.jpg;*.jpeg;*.bmp)|*.png;*.jpg;*.jpeg;*.bmp|PNG (*.png)|*.png|JPEG (*.jpg;*.jpeg)|*.jpg;*.jpeg|Bitmap (*.bmp)|*.bmp",
            CheckFileExists = true,
            Multiselect = false
        };
        return dialog.ShowDialog() == true ? dialog.FileName : null;
    }
}
