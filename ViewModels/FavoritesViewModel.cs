using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using TwitchCategorySwitcher.Models;
using TwitchCategorySwitcher.Services;

namespace TwitchCategorySwitcher.ViewModels;

public partial class FavoritesViewModel(AppCoordinator state) : ObservableObject
{
    public AppCoordinator State { get; } = state;
    public ObservableCollection<TwitchCategory> Results { get; } = [];

    [ObservableProperty]
    private string searchQuery = string.Empty;

    [ObservableProperty]
    private TwitchCategory? selectedCategory;

    [RelayCommand]
    private async Task SearchAsync(CancellationToken cancellationToken)
    {
        Results.Clear();
        foreach (var category in await State.SearchCategoriesAsync(SearchQuery, cancellationToken))
        {
            Results.Add(category);
        }
    }

    [RelayCommand]
    private async Task AddAsync(CancellationToken cancellationToken)
    {
        if (SelectedCategory is null) return;
        if (!State.Settings.FavoriteCategories.Any(category => category.Id == SelectedCategory.Id))
        {
            State.Settings.FavoriteCategories.Add(SelectedCategory);
            await State.SaveSettingsAsync(cancellationToken);
        }
    }

    [RelayCommand]
    private async Task RemoveAsync(TwitchCategory? category, CancellationToken cancellationToken)
    {
        if (category is null) return;
        State.Settings.FavoriteCategories.RemoveAll(item => item.Id == category.Id);
        await State.SaveSettingsAsync(cancellationToken);
    }

    [RelayCommand]
    private Task SetCategoryAsync(TwitchCategory? category, CancellationToken cancellationToken) =>
        category is null ? Task.CompletedTask : State.SetManualCategoryAsync(category, cancellationToken);
}
