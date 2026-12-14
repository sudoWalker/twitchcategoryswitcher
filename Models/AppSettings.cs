namespace TwitchCategorySwitcher.Models;

public sealed class AppSettings
{
    public int SchemaVersion { get; set; } = 1;
    public string Language { get; set; } = "en";
    public string Theme { get; set; } = "dark";
    public string TwitchClientId { get; set; } = string.Empty;
    public string TwitchRedirectUri { get; set; } = "http://localhost:17642/twitch/";
    public string SteamId { get; set; } = string.Empty;
    public string SteamWebApiKey { get; set; } = string.Empty;
    public string TwitchAccessToken { get; set; } = string.Empty;
    public string TwitchRefreshToken { get; set; } = string.Empty;
    public bool MonitoringEnabled { get; set; }
    public bool AutomaticSwitchingEnabled { get; set; }
    public bool CategoryLocked { get; set; }
    public bool TestMode { get; set; } = true;
    public bool AllowLiveWrites { get; set; }
    public bool NotificationsEnabled { get; set; } = true;
    public bool StartWithWindows { get; set; }
    public int MonitoringIntervalSeconds { get; set; } = 5;
    public int ExitGraceSeconds { get; set; } = 30;
    public System.Collections.ObjectModel.ObservableCollection<CustomGame> CustomGames { get; set; } = [];
    public List<CategoryMapping> CategoryMappings { get; set; } = [];
    public List<SwitchRule> Rules { get; set; } = [];
    public List<TwitchCategory> FavoriteCategories { get; set; } = [];
    public List<ActivityEntry> ActivityEntries { get; set; } = [];
    public int SuccessfulSwitchCount { get; set; }
}
