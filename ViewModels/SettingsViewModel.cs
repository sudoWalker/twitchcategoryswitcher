using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using TwitchCategorySwitcher.Services;

namespace TwitchCategorySwitcher.ViewModels;

public partial class SettingsViewModel : ObservableObject
{
    private readonly LocalizationService localization;
    private readonly ThemeService themeService;
    public AppCoordinator State { get; }

    [ObservableProperty]
    private string selectedLanguage;
    [ObservableProperty]
    private string selectedTheme;

    public SettingsViewModel(LocalizationService localization, ThemeService themeService, AppCoordinator state)
    {
        this.localization = localization;
        this.themeService = themeService;
        State = state;
        selectedLanguage = localization.CurrentLanguage;
        selectedTheme = themeService.CurrentTheme;
        localization.LanguageChanged += (_, _) => SelectedLanguage = localization.CurrentLanguage;
        themeService.ThemeChanged += (_, _) => SelectedTheme = themeService.CurrentTheme;
    }

    partial void OnSelectedThemeChanged(string value)
    {
        if (value is "dark" or "light")
        {
            themeService.SetTheme(value);
            State.Settings.Theme = value;
        }
    }

    partial void OnSelectedLanguageChanged(string value)
    {
        if (value is "de" or "en")
        {
            localization.SetLanguage(value);
            State.Settings.Language = value;
        }
    }

    [RelayCommand]
    private Task SaveAsync(CancellationToken cancellationToken) => State.SaveSettingsAsync(cancellationToken);
}
