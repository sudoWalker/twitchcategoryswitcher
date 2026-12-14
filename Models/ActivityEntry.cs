namespace TwitchCategorySwitcher.Models;

public sealed record ActivityEntry(DateTimeOffset Timestamp, string Kind, string Message);
