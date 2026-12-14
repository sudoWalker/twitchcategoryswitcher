using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using TwitchCategorySwitcher.Helpers;
using TwitchCategorySwitcher.Models;
using TwitchCategorySwitcher.Services;

namespace TwitchCategorySwitcher.ViewModels;

public partial class MainWindowViewModel : ObservableObject, IDisposable
{
    private readonly PageRegistry pages;
    private readonly LocalizationService localization;
    public AppCoordinator State { get; }
    private PageId selectedPage = PageId.Dashboard;

    [ObservableProperty]
    private object currentPage;

    public string Version => VersionInfo.DisplayVersion;
    public string PageTitle => localization.Get($"Page{selectedPage}");
    public string PageDescription => localization.Get($"Page{selectedPage}Description");

    public MainWindowViewModel(PageRegistry pages, LocalizationService localization, AppCoordinator state)
    {
        this.pages = pages;
        this.localization = localization;
        State = state;
        currentPage = pages.Get(PageId.Dashboard);
        localization.LanguageChanged += OnLanguageChanged;
    }

    [RelayCommand]
    private void Navigate(string? pageName)
    {
        if (!Enum.TryParse(pageName, out PageId pageId) || !Enum.IsDefined(pageId))
        {
            return;
        }

        selectedPage = pageId;
        CurrentPage = pages.Get(pageId);
        OnPropertyChanged(nameof(PageTitle));
        OnPropertyChanged(nameof(PageDescription));
    }

    private void OnLanguageChanged(object? sender, EventArgs e)
    {
        OnPropertyChanged(nameof(PageTitle));
        OnPropertyChanged(nameof(PageDescription));
    }

    public void Dispose() => localization.LanguageChanged -= OnLanguageChanged;
}
