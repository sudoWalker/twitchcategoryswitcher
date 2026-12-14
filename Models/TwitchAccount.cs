namespace TwitchCategorySwitcher.Models;

public sealed record TwitchAccount(string UserId, string DisplayName, string? ProfileImageUrl);

public sealed record TwitchChannel(string? CategoryId, string? CategoryName, bool IsLive);

public sealed record TwitchCategory(string Id, string Name, string? BoxArtUrl);
