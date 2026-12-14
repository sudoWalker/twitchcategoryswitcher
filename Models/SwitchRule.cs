using System.Text.Json.Serialization;

namespace TwitchCategorySwitcher.Models;

public enum GameEventKind
{
    GameStarted,
    GameRunning,
    GameClosedNormally,
    GameCrashed,
    UnknownGameExit,
    WaitingForRestart,
    GameSwitched,
    GameMinimized,
    NoGameRunning,
    UnknownGame,
    MultipleGamesRunning,
    SteamDisconnected,
    TwitchDisconnected,
    InternetDisconnected,
    StreamOffline,
    ManualOverride
}

public enum CategoryAction
{
    KeepCurrentCategory,
    SetSpecificCategory,
    RestorePreviousCategory,
    UseDetectedGameCategory,
    PauseAutomaticSwitching,
    AskForConfirmation
}

public sealed class SwitchRule
{
    public GameEventKind State { get; set; }
    public bool Enabled { get; set; }
    public int DelaySeconds { get; set; }
    public CategoryAction Action { get; set; } = CategoryAction.KeepCurrentCategory;
    public string? TargetCategoryId { get; set; }
    public string? TargetCategoryName { get; set; }
    public bool LiveOnly { get; set; }

    [JsonIgnore]
    public string DisplayName => System.Windows.Application.Current.TryFindResource($"State{State}")?.ToString()
        ?? State.ToString();

    [JsonIgnore]
    public bool IsAvailable => State is GameEventKind.GameStarted or GameEventKind.GameRunning
        or GameEventKind.UnknownGameExit or GameEventKind.GameSwitched or GameEventKind.NoGameRunning;
}

public sealed record RuleActionOption(CategoryAction Action, string DisplayName)
{
    public override string ToString() => DisplayName;
}
