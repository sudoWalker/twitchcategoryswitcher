using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using TwitchCategorySwitcher.Services;

namespace TwitchCategorySwitcher.ViewModels;

public partial class AccountsViewModel(AppCoordinator state) : ObservableObject
{
    public AppCoordinator State { get; } = state;

    [RelayCommand]
    private Task ConnectTwitchAsync(CancellationToken cancellationToken) => State.ConnectTwitchAsync(cancellationToken);

    [RelayCommand]
    private Task DisconnectTwitchAsync(CancellationToken cancellationToken) => State.DisconnectTwitchAsync(cancellationToken);

    [RelayCommand]
    private Task ConnectSteamAsync(CancellationToken cancellationToken) => State.ConnectSteamAsync(cancellationToken);

    [RelayCommand]
    private Task DisconnectSteamAsync(CancellationToken cancellationToken) => State.DisconnectSteamAsync(cancellationToken);

    [RelayCommand]
    private Task SaveAsync(CancellationToken cancellationToken) => State.SaveSettingsAsync(cancellationToken);
}
