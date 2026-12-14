using System.Collections.ObjectModel;
using System.Text.Json.Serialization;
using CommunityToolkit.Mvvm.ComponentModel;

namespace TwitchCategorySwitcher.Models;

public partial class CustomGame : ObservableObject
{
    public string Id { get; set; } = Guid.NewGuid().ToString("N");
    public string Name { get; set; } = string.Empty;
    public string ExecutablePath { get; set; } = string.Empty;
    public string? TwitchCategoryId { get; set; }
    public string? TwitchCategoryName { get; set; }
    public bool AutomaticSwitchingEnabled { get; set; } = true;

    [ObservableProperty]
    private string? thumbnailPath;

    [ObservableProperty]
    [property: JsonIgnore]
    private string categorySearchQuery = string.Empty;

    [JsonIgnore]
    public ObservableCollection<TwitchCategory> CategoryOptions { get; } = [];

    [ObservableProperty]
    [property: JsonIgnore]
    private string categorySearchStatus = string.Empty;
}
