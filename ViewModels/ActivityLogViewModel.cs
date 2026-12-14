using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using TwitchCategorySwitcher.Services;

namespace TwitchCategorySwitcher.ViewModels;

public partial class ActivityLogViewModel(AppCoordinator state) : ObservableObject
{
    public AppCoordinator State { get; } = state;

    [RelayCommand]
    private Task ClearAsync(CancellationToken cancellationToken) => State.ClearActivityAsync(cancellationToken);
}
