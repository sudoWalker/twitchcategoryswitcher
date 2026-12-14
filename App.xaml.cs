using System.Windows;
using Microsoft.Extensions.DependencyInjection;
using System.Net.Http;
using TwitchCategorySwitcher.Interfaces;
using TwitchCategorySwitcher.Services;
using TwitchCategorySwitcher.ViewModels;

namespace TwitchCategorySwitcher;

public partial class App : System.Windows.Application
{
    private ServiceProvider? serviceProvider;
    private TrayService? trayService;

    protected override async void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        var services = new ServiceCollection();
        services.AddSingleton(new HttpClient { Timeout = TimeSpan.FromSeconds(20) });
        services.AddSingleton<ISettingsStore, ProtectedSettingsStore>();
        services.AddSingleton<ITwitchService, TwitchService>();
        services.AddSingleton<ISteamService, SteamService>();
        services.AddSingleton<IGameDetectionService, GameDetectionService>();
        services.AddSingleton<IExecutablePicker, ExecutablePicker>();
        services.AddSingleton<IThumbnailPicker, ThumbnailPicker>();
        services.AddSingleton<LocalizationService>();
        services.AddSingleton<ThemeService>();
        services.AddSingleton<AppCoordinator>();
        services.AddSingleton<DashboardViewModel>();
        services.AddSingleton<SteamLibraryViewModel>();
        services.AddSingleton<CustomGamesViewModel>();
        services.AddSingleton<SwitchRulesViewModel>();
        services.AddSingleton<BehaviorViewModel>();
        services.AddSingleton<FavoritesViewModel>();
        services.AddSingleton<ActivityLogViewModel>();
        services.AddSingleton<AccountsViewModel>();
        services.AddSingleton<SettingsViewModel>();
        services.AddSingleton<PageRegistry>();
        services.AddSingleton<MainWindowViewModel>();
        services.AddTransient<MainWindow>();

        serviceProvider = services.BuildServiceProvider(validateScopes: true);
        MainWindow = serviceProvider.GetRequiredService<MainWindow>();
        MainWindow.Show();
        var state = serviceProvider.GetRequiredService<AppCoordinator>();
        trayService = new TrayService(MainWindow, state);
        await state.InitializeAsync(CancellationToken.None);
    }

    protected override void OnExit(ExitEventArgs e)
    {
        trayService?.Dispose();
        serviceProvider?.Dispose();
        base.OnExit(e);
    }
}
