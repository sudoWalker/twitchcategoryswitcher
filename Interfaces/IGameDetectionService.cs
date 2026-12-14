using TwitchCategorySwitcher.Models;

namespace TwitchCategorySwitcher.Interfaces;

public interface IGameDetectionService
{
    IReadOnlyList<DetectedGame> Detect(
        IReadOnlyList<SteamGameSummary> steamGames,
        IReadOnlyList<CustomGame> customGames,
        CancellationToken cancellationToken);
}
