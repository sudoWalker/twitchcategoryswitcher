using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using TwitchCategorySwitcher.Interfaces;
using TwitchCategorySwitcher.Models;

namespace TwitchCategorySwitcher.Services;

public sealed class GameDetectionService : IGameDetectionService
{
    public IReadOnlyList<DetectedGame> Detect(
        IReadOnlyList<SteamGameSummary> steamGames,
        IReadOnlyList<CustomGame> customGames,
        CancellationToken cancellationToken)
    {
        var steamPaths = steamGames
            .Where(game => game.IsInstalled && !string.IsNullOrWhiteSpace(game.InstallDirectory))
            .Select(game => (Game: game, Path: NormalizeDirectory(game.InstallDirectory!)))
            .ToArray();
        var steamProcessNames = steamGames
            .Select(game => (
                Game: game,
                GameName: NormalizeProcessName(game.Name),
                InstallName: string.IsNullOrWhiteSpace(game.InstallDirectory)
                    ? string.Empty
                    : NormalizeProcessName(Path.GetFileName(Path.TrimEndingDirectorySeparator(game.InstallDirectory)))))
            .ToArray();
        var customPaths = customGames
            .Where(game => !string.IsNullOrWhiteSpace(game.ExecutablePath))
            .Select(game => (
                Game: game,
                Path: Path.GetFullPath(game.ExecutablePath),
                ExecutableName: NormalizeProcessName(Path.GetFileNameWithoutExtension(game.ExecutablePath)),
                GameName: NormalizeProcessName(game.Name)))
            .ToArray();
        var detected = new Dictionary<string, DetectedGame>(StringComparer.OrdinalIgnoreCase);

        foreach (var process in Process.GetProcesses())
        {
            using (process)
            {
                cancellationToken.ThrowIfCancellationRequested();
                string? executable;
                try
                {
                    executable = process.MainModule?.FileName;
                }
                catch (Exception ex) when (ex is Win32Exception or InvalidOperationException
                    or UnauthorizedAccessException or NotSupportedException)
                {
                    executable = null;
                }

                string processName;
                try
                {
                    processName = NormalizeProcessName(process.ProcessName);
                }
                catch (Exception ex) when (ex is Win32Exception or InvalidOperationException)
                {
                    processName = string.Empty;
                }

                var custom = customPaths.FirstOrDefault(entry =>
                    (!string.IsNullOrWhiteSpace(executable)
                        && string.Equals(entry.Path, executable, StringComparison.OrdinalIgnoreCase))
                    || (processName.Length > 0
                        && (string.Equals(processName, entry.ExecutableName, StringComparison.OrdinalIgnoreCase)
                            || (entry.GameName.Length >= 7
                                && processName.StartsWith(entry.GameName, StringComparison.OrdinalIgnoreCase)))));
                if (custom.Game is not null)
                {
                    detected[custom.Game.Id] = new DetectedGame(custom.Game.Id, custom.Game.Name, process.Id);
                    continue;
                }

                SteamGameSummary? steamGame = null;
                if (!string.IsNullOrWhiteSpace(executable))
                {
                    steamGame = steamPaths.FirstOrDefault(entry =>
                        executable.StartsWith(entry.Path, StringComparison.OrdinalIgnoreCase)).Game;
                }
                if (steamGame is null && processName.Length > 0)
                {
                    steamGame = steamProcessNames.FirstOrDefault(entry =>
                        IsProcessNameMatch(processName, entry.GameName)
                        || IsProcessNameMatch(processName, entry.InstallName)).Game;
                }
                if (steamGame is not null)
                {
                    detected[steamGame.GameId] = new DetectedGame(steamGame.GameId, steamGame.Name, process.Id);
                }
            }
        }

        return detected.Values.ToArray();
    }

    private static string NormalizeDirectory(string directory) =>
        Path.TrimEndingDirectorySeparator(Path.GetFullPath(directory)) + Path.DirectorySeparatorChar;

    private static string NormalizeProcessName(string value) =>
        string.Concat(value.Where(char.IsLetterOrDigit).Select(char.ToUpperInvariant));

    private static bool IsProcessNameMatch(string processName, string gameName) =>
        gameName.Length >= 6
        && (string.Equals(processName, gameName, StringComparison.OrdinalIgnoreCase)
            || processName.StartsWith(gameName, StringComparison.OrdinalIgnoreCase));
}
