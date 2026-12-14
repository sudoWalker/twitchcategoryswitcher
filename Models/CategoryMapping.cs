namespace TwitchCategorySwitcher.Models;

public sealed class CategoryMapping
{
    public string GameId { get; set; } = string.Empty;
    public string CategoryId { get; set; } = string.Empty;
    public string CategoryName { get; set; } = string.Empty;
    public string? BoxArtUrl { get; set; }
    public bool AutomaticSwitchingEnabled { get; set; } = true;
}
