using System.Collections.ObjectModel;
using System.ComponentModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using TwitchCategorySwitcher.Models;
using TwitchCategorySwitcher.Services;

namespace TwitchCategorySwitcher.ViewModels;

public partial class BehaviorViewModel : ObservableObject
{
    private readonly LocalizationService localization;

    public AppCoordinator State { get; }
    public ObservableCollection<TwitchCategory> CategoryResults { get; } = [];

    public SwitchRule NoGameRule
    {
        get
        {
            var rule = State.Settings.Rules.FirstOrDefault(item => item.State == GameEventKind.NoGameRunning);
            if (rule is not null) return rule;
            rule = new SwitchRule { State = GameEventKind.NoGameRunning, LiveOnly = false };
            State.Settings.Rules.Add(rule);
            return rule;
        }
    }

    [ObservableProperty]
    private string categoryQuery = string.Empty;

    [ObservableProperty]
    private TwitchCategory? selectedCategory;

    [ObservableProperty]
    private string categorySearchStatus = string.Empty;

    public BehaviorViewModel(AppCoordinator state, LocalizationService localization)
    {
        State = state;
        this.localization = localization;
        State.PropertyChanged += OnStatePropertyChanged;
        RestoreSelectedCategory();
    }

    partial void OnSelectedCategoryChanged(TwitchCategory? value)
    {
        if (value is null) return;
        NoGameRule.TargetCategoryId = value.Id;
        NoGameRule.TargetCategoryName = value.Name;
        NoGameRule.Action = CategoryAction.SetSpecificCategory;
        NoGameRule.DelaySeconds = 0;
        NoGameRule.LiveOnly = false;
        CategoryQuery = value.Name;
        CategorySearchStatus = string.Empty;
    }

    [RelayCommand]
    private async Task SearchCategoriesAsync(CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(CategoryQuery))
        {
            CategorySearchStatus = localization.Get("EnterCategorySearch");
            return;
        }

        CategorySearchStatus = localization.Get("SearchingCategories");
        var matches = await State.SearchCategoriesAsync(CategoryQuery, cancellationToken);
        CategoryResults.Clear();
        foreach (var category in matches) CategoryResults.Add(category);
        SelectedCategory = matches.FirstOrDefault(category => category.Id == NoGameRule.TargetCategoryId);
        CategorySearchStatus = matches.Count == 0 ? localization.Get("NoCategoriesFound") : string.Empty;
    }

    [RelayCommand]
    private async Task SaveAsync(CancellationToken cancellationToken)
    {
        NoGameRule.DelaySeconds = 0;
        NoGameRule.LiveOnly = false;
        State.Settings.ExitGraceSeconds = Math.Clamp(State.Settings.ExitGraceSeconds, 30, 600);
        if (NoGameRule.Enabled && string.IsNullOrWhiteSpace(NoGameRule.TargetCategoryId))
        {
            CategorySearchStatus = localization.Get("ChooseDefaultCategoryFirst");
            return;
        }
        await State.SaveSettingsAsync(cancellationToken);
        OnPropertyChanged(nameof(State));
    }

    private void OnStatePropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName != nameof(AppCoordinator.Settings)) return;
        OnPropertyChanged(nameof(NoGameRule));
        RestoreSelectedCategory();
    }

    private void RestoreSelectedCategory()
    {
        var rule = NoGameRule;
        rule.DelaySeconds = 0;
        rule.LiveOnly = false;
        CategoryResults.Clear();
        if (string.IsNullOrWhiteSpace(rule.TargetCategoryId) || string.IsNullOrWhiteSpace(rule.TargetCategoryName))
        {
            SelectedCategory = null;
            CategoryQuery = string.Empty;
            return;
        }

        var savedCategory = new TwitchCategory(rule.TargetCategoryId, rule.TargetCategoryName, null);
        CategoryResults.Add(savedCategory);
        SelectedCategory = savedCategory;
    }
}
