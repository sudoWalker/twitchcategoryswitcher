namespace TwitchCategorySwitcher.Models;

public sealed record SteamGameSummary(
    string Name,
    uint AppId,
    bool IsInstalled,
    string? TwitchCategory,
    bool AutomaticSwitchingEnabled,
    string? InstallDirectory = null,
    string? CoverUrl = null,
    string? IconUrl = null)
{
    public string GameId => $"steam:{AppId}";
    public string? DisplayImageUrl => CoverUrl ?? IconUrl;
}
