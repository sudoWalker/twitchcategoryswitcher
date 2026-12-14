using System.IO;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using TwitchCategorySwitcher.Interfaces;
using TwitchCategorySwitcher.Models;
using TwitchCategorySwitcher.Services;
using System.Collections.ObjectModel;

namespace TwitchCategorySwitcher.ViewModels;

public partial class CustomGamesViewModel(AppCoordinator state, IExecutablePicker executablePicker,
    IThumbnailPicker thumbnailPicker, LocalizationService localization) : ObservableObject
{
    public AppCoordinator State { get; } = state;
    [RelayCommand]
    private async Task SearchCategoriesAsync(CustomGame? game, CancellationToken cancellationToken)
    {
        if (game is null) return;
        if (string.IsNullOrWhiteSpace(game.CategorySearchQuery))
        {
            game.CategorySearchQuery = game.Name;
        }
        game.CategorySearchStatus = localization.Get("SearchingCategories");
        var matches = await State.SearchCategoriesAsync(game.CategorySearchQuery, cancellationToken);
        game.CategoryOptions.Clear();
        foreach (var category in matches) game.CategoryOptions.Add(category);
        game.CategorySearchStatus = matches.Count == 0 ? localization.Get("NoCategoriesFound") : string.Empty;
    }

    [RelayCommand]
    private async Task SaveCategoryAsync(CustomGame? game, CancellationToken cancellationToken)
    {
        if (game is null || string.IsNullOrWhiteSpace(game.TwitchCategoryId)) return;
        var category = game.CategoryOptions.FirstOrDefault(item => item.Id == game.TwitchCategoryId);
        if (category is null) return;
        game.TwitchCategoryName = category.Name;
        await State.SaveSettingsAsync(cancellationToken);
    }

    [RelayCommand]
    private async Task AddThumbnailAsync(CustomGame? game, CancellationToken cancellationToken)
    {
        if (game is null) return;
        var sourcePath = thumbnailPicker.PickThumbnail();
        if (sourcePath is null) return;

        try
        {
            var extension = Path.GetExtension(sourcePath).ToLowerInvariant();
            var thumbnailFolder = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
                "TwitchCategorySwitcher", "Thumbnails");
            Directory.CreateDirectory(thumbnailFolder);
            var destinationPath = Path.Combine(thumbnailFolder, $"{game.Id}-{Guid.NewGuid():N}{extension}");
            await using (var source = new FileStream(sourcePath, FileMode.Open, FileAccess.Read, FileShare.Read, 81920, true))
            await using (var destination = new FileStream(destinationPath, FileMode.CreateNew, FileAccess.Write, FileShare.None, 81920, true))
            {
                await source.CopyToAsync(destination, cancellationToken);
            }

            game.ThumbnailPath = destinationPath;
            await State.SaveSettingsAsync(cancellationToken);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            State.Record("Custom Games", "Could not import the thumbnail. Check access to the selected image and app data folder.");
        }
    }

    [RelayCommand]
    private async Task AddGameAsync(CancellationToken cancellationToken)
    {
        var path = executablePicker.PickExecutable();
        if (path is null)
        {
            return;
        }
        path = Path.GetFullPath(path);
        if (State.Settings.CustomGames.Any(game =>
            string.Equals(game.ExecutablePath, path, StringComparison.OrdinalIgnoreCase)))
        {
            State.Record("Custom Games", "This executable is already listed.");
            return;
        }
        State.Settings.CustomGames.Add(new CustomGame
        {
            Name = Path.GetFileNameWithoutExtension(path),
            ExecutablePath = path
        });
        await State.SaveSettingsAsync(cancellationToken);
    }

    [RelayCommand]
    private async Task RemoveGameAsync(CustomGame? game, CancellationToken cancellationToken)
    {
        if (game is null) return;
        State.Settings.CustomGames.Remove(game);
        State.Settings.CategoryMappings.RemoveAll(mapping => mapping.GameId == game.Id);
        await State.SaveSettingsAsync(cancellationToken);
    }

    [RelayCommand]
    private Task SaveAsync(CancellationToken cancellationToken) => State.SaveSettingsAsync(cancellationToken);
}
