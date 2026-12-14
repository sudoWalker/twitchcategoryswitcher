using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using TwitchCategorySwitcher.Models;
using TwitchCategorySwitcher.Services;

namespace TwitchCategorySwitcher.ViewModels;

public partial class DashboardViewModel : ObservableObject
{
    private readonly LocalizationService localization;

    public AppCoordinator State { get; }
    public ObservableCollection<TwitchCategory> CategoryResults { get; } = [];

    [ObservableProperty]
    private string categoryQuery = string.Empty;

    [ObservableProperty]
    private TwitchCategory? selectedCategory;

    [ObservableProperty]
    private string categorySearchStatus = string.Empty;

    public DashboardViewModel(AppCoordinator state, LocalizationService localization)
    {
        State = state;
        this.localization = localization;
    }

    partial void OnSelectedCategoryChanged(TwitchCategory? value) =>
        SetCategoryCommand.NotifyCanExecuteChanged();

    [RelayCommand]
    private Task ConnectTwitchAsync(CancellationToken cancellationToken) => State.ConnectTwitchAsync(cancellationToken);

    [RelayCommand]
    private Task DisconnectTwitchAsync(CancellationToken cancellationToken) => State.DisconnectTwitchAsync(cancellationToken);

    [RelayCommand]
    private Task ConnectSteamAsync(CancellationToken cancellationToken) => State.ConnectSteamAsync(cancellationToken);

    [RelayCommand]
    private Task DisconnectSteamAsync(CancellationToken cancellationToken) => State.DisconnectSteamAsync(cancellationToken);

    [RelayCommand]
    private void ToggleMonitoring()
    {
        if (State.IsMonitoring) State.StopMonitoring();
        else State.StartMonitoring();
    }

    [RelayCommand]
    private async Task ToggleAutomaticSwitchingAsync(CancellationToken cancellationToken)
    {
        await State.SetAutomaticSwitchingAsync(!State.Settings.AutomaticSwitchingEnabled, cancellationToken);
    }

    [RelayCommand]
    private async Task SearchCategoriesAsync(CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(CategoryQuery))
        {
            CategorySearchStatus = localization.Get("EnterCategorySearch");
            return;
        }

        if (!State.HasTwitchAccount)
        {
            CategorySearchStatus = localization.Get("ConnectTwitchForCategories");
            return;
        }

        CategorySearchStatus = localization.Get("SearchingCategories");
        var matches = await State.SearchCategoriesAsync(CategoryQuery, cancellationToken);
        CategoryResults.Clear();
        foreach (var category in matches)
        {
            CategoryResults.Add(category);
        }

        SelectedCategory = matches.FirstOrDefault(category => category.Id == State.TwitchChannel?.CategoryId);
        CategorySearchStatus = matches.Count == 0 ? localization.Get("NoCategoriesFound") : string.Empty;
    }

    [RelayCommand(CanExecute = nameof(CanSetCategory))]
    private Task SetCategoryAsync(CancellationToken cancellationToken) =>
        SelectedCategory is null
            ? Task.CompletedTask
            : State.SetManualCategoryAsync(SelectedCategory, cancellationToken);

    private bool CanSetCategory() => SelectedCategory is not null;

    [RelayCommand]
    private async Task ToggleCategoryLockAsync(CancellationToken cancellationToken)
    {
        await State.SetCategoryLockAsync(!State.Settings.CategoryLocked, cancellationToken);
    }
}
