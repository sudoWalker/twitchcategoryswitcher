using System.Windows;

namespace TwitchCategorySwitcher.Services;

public sealed class ThemeService
{
    public string CurrentTheme { get; private set; } = "dark";
    public event EventHandler? ThemeChanged;

    public void SetTheme(string theme)
    {
        if (theme is not ("dark" or "light")) return;
        if (CurrentTheme == theme) return;

        var dictionaries = System.Windows.Application.Current.Resources.MergedDictionaries;
        var current = dictionaries.FirstOrDefault(item => item.Source?.OriginalString.Contains("Themes/Palette", StringComparison.OrdinalIgnoreCase) == true);
        var replacement = new ResourceDictionary
        {
            Source = new Uri(theme == "light" ? "Themes/Palette.Light.xaml" : "Themes/Palette.xaml", UriKind.Relative)
        };
        if (current is null) dictionaries.Insert(0, replacement);
        else dictionaries[dictionaries.IndexOf(current)] = replacement;
        CurrentTheme = theme;
        ThemeChanged?.Invoke(this, EventArgs.Empty);
    }
}
