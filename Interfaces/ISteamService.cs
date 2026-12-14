using TwitchCategorySwitcher.Models;

namespace TwitchCategorySwitcher.Interfaces;

public interface ISteamService
{
    Task<string> ConnectAsync(CancellationToken cancellationToken);
    Task<SteamAccount?> GetAccountAsync(AppSettings settings, CancellationToken cancellationToken);
    Task<IReadOnlyList<SteamGameSummary>> GetLibraryAsync(AppSettings settings, CancellationToken cancellationToken);
}
