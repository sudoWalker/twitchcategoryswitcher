namespace TwitchCategorySwitcher.Models;

public sealed record CategorySuggestion(SteamGameSummary Game, TwitchCategory Category)
{
    public string? CoverUrl => Category.BoxArtUrl?.Replace("{width}", "90").Replace("{height}", "120");
}
