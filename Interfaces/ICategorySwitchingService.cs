namespace TwitchCategorySwitcher.Interfaces;

public interface ICategorySwitchingService
{
    Task SetCategoryAsync(string twitchCategoryId, CancellationToken cancellationToken);
}
