using TwitchCategorySwitcher.Models;

namespace TwitchCategorySwitcher.Interfaces;

public interface ITwitchService
{
    Task<TwitchAccount?> ConnectAsync(AppSettings settings, CancellationToken cancellationToken);
    Task<TwitchAccount?> GetAccountAsync(AppSettings settings, CancellationToken cancellationToken);
    Task<TwitchChannel?> GetChannelAsync(AppSettings settings, string userId, CancellationToken cancellationToken);
    Task<IReadOnlyList<TwitchCategory>> SearchCategoriesAsync(AppSettings settings, string query, CancellationToken cancellationToken);
    Task SetCategoryAsync(AppSettings settings, string userId, string categoryId, CancellationToken cancellationToken);
}
