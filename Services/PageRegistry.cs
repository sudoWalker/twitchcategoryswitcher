using TwitchCategorySwitcher.Models;
using TwitchCategorySwitcher.ViewModels;

namespace TwitchCategorySwitcher.Services;

public sealed class PageRegistry
{
    private readonly IReadOnlyDictionary<PageId, object> pages;

    public PageRegistry(
        DashboardViewModel dashboard,
        SteamLibraryViewModel steamLibrary,
        CustomGamesViewModel customGames,
        SwitchRulesViewModel switchRules,
        BehaviorViewModel behavior,
        FavoritesViewModel favorites,
        ActivityLogViewModel activityLog,
        AccountsViewModel accounts,
        SettingsViewModel settings)
    {
        pages = new Dictionary<PageId, object>
        {
            [PageId.Dashboard] = dashboard,
            [PageId.SteamLibrary] = steamLibrary,
            [PageId.CustomGames] = customGames,
            [PageId.SwitchRules] = switchRules,
            [PageId.Behavior] = behavior,
            [PageId.Favorites] = favorites,
            [PageId.ActivityLog] = activityLog,
            [PageId.Accounts] = accounts,
            [PageId.Settings] = settings
        };
    }

    public object Get(PageId pageId) => pages[pageId];
}
