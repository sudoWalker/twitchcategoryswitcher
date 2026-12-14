using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using TwitchCategorySwitcher.Models;
using TwitchCategorySwitcher.Services;
using System.ComponentModel;

namespace TwitchCategorySwitcher.ViewModels;

public partial class SwitchRulesViewModel : ObservableObject
{
    public AppCoordinator State { get; }
    private readonly LocalizationService localization;

    public SwitchRulesViewModel(AppCoordinator state, LocalizationService localization)
    {
        State = state;
        this.localization = localization;
        localization.LanguageChanged += (_, _) => OnPropertyChanged(nameof(AvailableActions));
        State.PropertyChanged += OnStatePropertyChanged;
    }

    public IEnumerable<SwitchRule> Rules => State.Settings.Rules
        .Where(rule => rule.State != GameEventKind.NoGameRunning);

    public IReadOnlyList<RuleActionOption> AvailableActions => Enum.GetValues<CategoryAction>()
        .Select(action => new RuleActionOption(action, localization.Get($"Action{action}"))).ToArray();

    private void OnStatePropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(AppCoordinator.Settings)) OnPropertyChanged(nameof(Rules));
    }

    [RelayCommand]
    private Task SaveAsync(CancellationToken cancellationToken) => State.SaveSettingsAsync(cancellationToken);
}
