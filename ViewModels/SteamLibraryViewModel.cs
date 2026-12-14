using System.Collections.ObjectModel;
using System.Windows.Data;
using System.ComponentModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using TwitchCategorySwitcher.Models;
using TwitchCategorySwitcher.Services;

namespace TwitchCategorySwitcher.ViewModels;

public partial class SteamLibraryViewModel : ObservableObject
{
    private readonly LocalizationService localization;
    public AppCoordinator State { get; }
    public CustomGamesViewModel CustomGames { get; }
    public ObservableCollection<SteamGameSummary> Games => State.Games;
    public ICollectionView FilteredGames { get; }
    public bool HasGames => !FilteredGames.IsEmpty;
    public bool IsEmpty => !HasGames;

    public SteamLibraryViewModel(AppCoordinator state, LocalizationService localization, CustomGamesViewModel customGames)
    {
        State = state;
        this.localization = localization;
        CustomGames = customGames;
        FilteredGames = CollectionViewSource.GetDefaultView(Games);
        FilteredGames.Filter = item => item is SteamGameSummary game
            && (!InstalledOnly || game.IsInstalled)
            && (!UnmappedOnly || string.IsNullOrWhiteSpace(game.TwitchCategory))
            && (string.IsNullOrWhiteSpace(SearchText)
                || game.Name.Contains(SearchText, StringComparison.OrdinalIgnoreCase)
                || game.AppId.ToString().Contains(SearchText, StringComparison.OrdinalIgnoreCase));
        Games.CollectionChanged += (_, _) =>
        {
            OnPropertyChanged(nameof(HasGames));
            OnPropertyChanged(nameof(IsEmpty));
        };
    }

    partial void OnSearchTextChanged(string value) => RefreshFilter();
    partial void OnInstalledOnlyChanged(bool value) => RefreshFilter();
    partial void OnUnmappedOnlyChanged(bool value) => RefreshFilter();

    private void RefreshFilter()
    {
        FilteredGames.Refresh();
        OnPropertyChanged(nameof(HasGames));
        OnPropertyChanged(nameof(IsEmpty));
    }

    [ObservableProperty]
    private string searchText = string.Empty;

    [ObservableProperty]
    private bool installedOnly;

    [ObservableProperty]
    private bool unmappedOnly;

    [ObservableProperty]
    private bool isGridView = true;

    public ObservableCollection<CategorySuggestion> Suggestions { get; } = [];
    public ObservableCollection<TwitchCategory> CategoryResults { get; } = [];

    public bool HasSelectedGame => SelectedGame is not null;

    [ObservableProperty]
    private SteamGameSummary? selectedGame;

    [ObservableProperty]
    private string categoryQuery = string.Empty;

    [ObservableProperty]
    private TwitchCategory? selectedCategory;

    [ObservableProperty]
    private bool selectedGameAutomaticSwitchingEnabled = true;

    [ObservableProperty]
    private string categorySearchStatus = string.Empty;

    [ObservableProperty]
    private string suggestionStatus = string.Empty;

    partial void OnSelectedGameChanged(SteamGameSummary? value)
    {
        OnPropertyChanged(nameof(HasSelectedGame));
        CategoryResults.Clear();
        CategorySearchStatus = string.Empty;
        SelectedCategory = null;
        if (value is null)
        {
            CategoryQuery = string.Empty;
            SelectGameCommand.NotifyCanExecuteChanged();
            SaveGameMappingCommand.NotifyCanExecuteChanged();
            return;
        }

        CategoryQuery = value.TwitchCategory ?? value.Name;
        SelectedGameAutomaticSwitchingEnabled = value.AutomaticSwitchingEnabled;
        var savedMapping = State.Settings.CategoryMappings.FirstOrDefault(item => item.GameId == value.GameId);
        if (savedMapping is not null && !string.IsNullOrWhiteSpace(savedMapping.CategoryId))
        {
            var savedCategory = new TwitchCategory(savedMapping.CategoryId, savedMapping.CategoryName, savedMapping.BoxArtUrl);
            CategoryResults.Add(savedCategory);
            SelectedCategory = savedCategory;
        }

        SelectGameCommand.NotifyCanExecuteChanged();
        SaveGameMappingCommand.NotifyCanExecuteChanged();
    }

    partial void OnSelectedCategoryChanged(TwitchCategory? value) => SaveGameMappingCommand.NotifyCanExecuteChanged();

    partial void OnSelectedGameAutomaticSwitchingEnabledChanged(bool value) => SaveGameMappingCommand.NotifyCanExecuteChanged();

    [RelayCommand]
    private void ShowGrid() => IsGridView = true;

    [RelayCommand]
    private void ShowList() => IsGridView = false;

    [RelayCommand]
    private void SelectGame(SteamGameSummary? game) => SelectedGame = game;

    [RelayCommand]
    private void CloseGameMapping() => SelectedGame = null;

    [RelayCommand]
    private async Task SearchGameCategoriesAsync(CancellationToken cancellationToken)
    {
        if (SelectedGame is null) return;
        if (string.IsNullOrWhiteSpace(CategoryQuery))
        {
            CategorySearchStatus = localization.Get("EnterCategorySearch");
            return;
        }
        if (!State.HasTwitchAccount)
        {
            CategorySearchStatus = localization.Get("ConnectTwitchForCategories");
            return;
        }

        CategorySearchStatus = localization.Get("SearchingCategories");
        var matches = await State.SearchCategoriesAsync(CategoryQuery, cancellationToken);
        CategoryResults.Clear();
        foreach (var category in matches)
        {
            CategoryResults.Add(category);
        }

        var currentCategoryId = State.Settings.CategoryMappings
            .FirstOrDefault(item => item.GameId == SelectedGame.GameId)?.CategoryId;
        SelectedCategory = matches.FirstOrDefault(category => category.Id == currentCategoryId);
        CategorySearchStatus = matches.Count == 0 ? localization.Get("NoCategoriesFound") : string.Empty;
    }

    [RelayCommand(CanExecute = nameof(CanSaveGameMapping))]
    private async Task SaveGameMappingAsync(CancellationToken cancellationToken)
    {
        if (SelectedGame is null || SelectedCategory is null) return;
        var gameId = SelectedGame.GameId;
        var saved = await State.SaveGameCategoryMappingAsync(SelectedGame, SelectedCategory,
            SelectedGameAutomaticSwitchingEnabled, cancellationToken);
        if (saved)
        {
            SelectedGame = Games.FirstOrDefault(game => game.GameId == gameId);
        }
    }

    private bool CanSaveGameMapping() => SelectedGame is not null && SelectedCategory is not null;

    [RelayCommand]
    private async Task RefreshLibraryAsync(CancellationToken cancellationToken)
    {
        await State.RefreshLibraryAsync(cancellationToken);
        Suggestions.Clear();
        SuggestionStatus = string.Empty;
    }

    [RelayCommand]
    private async Task FindCoverSuggestionsAsync(CancellationToken cancellationToken)
    {
        if (!State.HasTwitchAccount) return;
        var candidates = Games.Where(game =>
                !State.Settings.CategoryMappings.Any(mapping => mapping.GameId == game.GameId))
            .ToArray();
        if (candidates.Length == 0)
        {
            SuggestionStatus = localization.Get("CoverSearchComplete");
            return;
        }
        var assigned = 0;
        foreach (var game in candidates)
        {
            cancellationToken.ThrowIfCancellationRequested();
            SuggestionStatus = $"{localization.Get("CoverSearching")} {game.Name}";
            var matches = await State.SearchCategoriesAsync(game.Name, cancellationToken);
            var best = matches
                .Where(category => !string.IsNullOrWhiteSpace(category.BoxArtUrl))
                .Select(category => (Category: category, Score: NameMatchScore(game.Name, category.Name)))
                .OrderByDescending(candidate => candidate.Score)
                .FirstOrDefault();
            if (best.Category is not null && best.Score >= 0.65)
            {
                State.Settings.CategoryMappings.Add(new CategoryMapping
                {
                    GameId = game.GameId,
                    CategoryId = best.Category.Id,
                    CategoryName = best.Category.Name,
                    BoxArtUrl = best.Category.BoxArtUrl?.Replace("{width}", "300").Replace("{height}", "400"),
                    AutomaticSwitchingEnabled = true
                });
                assigned++;
            }
            await Task.Delay(100, cancellationToken);
        }
        if (assigned > 0)
        {
            await State.SaveSettingsAsync(cancellationToken);
            await State.RefreshLibraryAsync(cancellationToken);
        }
        SuggestionStatus = $"{localization.Get("CoverSearchBatchDone")} {assigned}";
        State.Record("Mapping", $"Automatic cover matching: {assigned} categories mapped from {candidates.Length} unassigned games; automatic switching enabled for mapped games.");
    }

    private static double NameMatchScore(string gameName, string categoryName)
    {
        static string Normalize(string value) => string.Join(' ', value
            .ToLowerInvariant()
            .Select(character => char.IsLetterOrDigit(character) ? character : ' ')
            .ToArray()
            .AsSpan()
            .ToString()
            .Split(' ', StringSplitOptions.RemoveEmptyEntries));

        var game = Normalize(gameName);
        var category = Normalize(categoryName);
        if (game.Length == 0 || category.Length == 0) return 0;
        if (game == category) return 1;
        if (game.StartsWith(category + " ", StringComparison.Ordinal) || category.StartsWith(game + " ", StringComparison.Ordinal))
            return (double)Math.Min(game.Length, category.Length) / Math.Max(game.Length, category.Length);
        var gameWords = game.Split(' ', StringSplitOptions.RemoveEmptyEntries).ToHashSet(StringComparer.Ordinal);
        var categoryWords = category.Split(' ', StringSplitOptions.RemoveEmptyEntries).ToHashSet(StringComparer.Ordinal);
        var overlap = gameWords.Intersect(categoryWords).Count();
        return (double)overlap / Math.Max(gameWords.Count, categoryWords.Count);
    }

}
