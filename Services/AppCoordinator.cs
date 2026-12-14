using System.Collections.ObjectModel;
using System.Windows.Threading;
using CommunityToolkit.Mvvm.ComponentModel;
using TwitchCategorySwitcher.Interfaces;
using TwitchCategorySwitcher.Models;

namespace TwitchCategorySwitcher.Services;

public sealed class AppCoordinator : ObservableObject, IDisposable
{
    private readonly ISettingsStore settingsStore;
    private readonly ITwitchService twitch;
    private readonly ISteamService steam;
    private readonly IGameDetectionService detector;
    private readonly LocalizationService localization;
    private readonly ThemeService themeService;
    private readonly GameStateMachine stateMachine = new();
    private readonly SemaphoreSlim categoryWriteGate = new(1, 1);
    private readonly SemaphoreSlim channelRefreshGate = new(1, 1);
    private readonly DispatcherTimer channelRefreshTimer = new() { Interval = TimeSpan.FromSeconds(15) };
    private CancellationTokenSource? monitoringCancellation;
    private CancellationTokenSource? decisionCancellation;
    private DateTimeOffset? pendingExitUntil;
    private bool unknownExitActive;
    private readonly DispatcherTimer countdownTimer = new() { Interval = TimeSpan.FromSeconds(1) };
    private DateTimeOffset? pendingSwitchAt;
    private DateTimeOffset nextChannelRefresh;
    private string? previousCategoryId;
    private string? lastDecisionKey;
    private TwitchAccount? twitchAccount;
    private SteamAccount? steamAccount;
    private TwitchChannel? twitchChannel;
    private DetectedGame? currentGame;
    private GameEventKind gameState = GameEventKind.NoGameRunning;
    private bool isMonitoring;
    private bool isBusy;
    private string statusMessage = "Ready";
    private int successfulSwitchCount;
    private bool loadedStartWithWindows;
    private bool settingsLoaded;
    public event EventHandler<ActivityEntry>? ActivityAdded;

    public AppSettings Settings { get; private set; } = new();
    public ObservableCollection<SteamGameSummary> Games { get; } = [];
    public ObservableCollection<ActivityEntry> Activities { get; } = [];
    public IEnumerable<ActivityEntry> RecentActivities => Activities.Take(5);
    public TwitchAccount? TwitchAccount
    {
        get => twitchAccount;
        private set { if (SetProperty(ref twitchAccount, value)) { OnPropertyChanged(nameof(HasTwitchAccount)); OnPropertyChanged(nameof(TwitchDisplayName)); OnPropertyChanged(nameof(CategoryDisplayName)); } }
    }
    public SteamAccount? SteamAccount
    {
        get => steamAccount;
        private set { if (SetProperty(ref steamAccount, value)) OnPropertyChanged(nameof(SteamDisplayName)); }
    }
    public TwitchChannel? TwitchChannel
    {
        get => twitchChannel;
        private set { if (SetProperty(ref twitchChannel, value)) OnPropertyChanged(nameof(CategoryDisplayName)); }
    }
    public DetectedGame? CurrentGame
    {
        get => currentGame;
        private set { if (SetProperty(ref currentGame, value)) { OnPropertyChanged(nameof(GameDisplayName)); OnPropertyChanged(nameof(CurrentGameCoverUrl)); } }
    }
    public GameEventKind GameState
    {
        get => gameState;
        private set { if (SetProperty(ref gameState, value)) OnPropertyChanged(nameof(GameStateDisplayName)); }
    }
    public bool IsMonitoring
    {
        get => isMonitoring;
        private set { if (SetProperty(ref isMonitoring, value)) OnPropertyChanged(nameof(MonitoringDisplayName)); }
    }
    public bool IsBusy { get => isBusy; private set => SetProperty(ref isBusy, value); }
    public string StatusMessage { get => statusMessage; private set => SetProperty(ref statusMessage, value); }
    public int SuccessfulSwitchCount { get => successfulSwitchCount; private set => SetProperty(ref successfulSwitchCount, value); }
    public string SteamId => Settings.SteamId;
    public bool HasTwitchAccount => TwitchAccount is not null;
    public bool HasSteamAccount => !string.IsNullOrWhiteSpace(Settings.SteamId);
    public string TwitchDisplayName => TwitchAccount?.DisplayName ?? localization.Get("NotConnected");
    public string SteamDisplayName => SteamAccount?.DisplayName
        ?? (HasSteamAccount ? Settings.SteamId : localization.Get("NotConnected"));
    public string CategoryDisplayName => TwitchChannel?.CategoryName is { Length: > 0 } name
        ? name
        : localization.Get(TwitchAccount is null ? "NotConnected" : "NoCategory");
    public string GameDisplayName => CurrentGame?.Name ?? localization.Get("NoGameDetected");
    public string? CurrentGameCoverUrl => Settings.CategoryMappings
        .FirstOrDefault(mapping => mapping.GameId == CurrentGame?.Id)?.BoxArtUrl;
    public string GameStateDisplayName => localization.Get($"State{GameState}");
    public string MonitoringDisplayName => IsMonitoring ? localization.Get("MonitoringActive") : localization.Get("MonitoringInactive");
    public string PendingSwitchDisplay => pendingSwitchAt is { } deadline
        ? $"{Math.Max(0, (int)Math.Ceiling((deadline - DateTimeOffset.UtcNow).TotalSeconds))} s"
        : localization.Get("NoSwitchPending");

    public AppCoordinator(ISettingsStore settingsStore, ITwitchService twitch, ISteamService steam,
        IGameDetectionService detector, LocalizationService localization, ThemeService themeService)
    {
        this.settingsStore = settingsStore;
        this.twitch = twitch;
        this.steam = steam;
        this.detector = detector;
        this.localization = localization;
        this.themeService = themeService;
        countdownTimer.Tick += (_, _) => OnPropertyChanged(nameof(PendingSwitchDisplay));
        channelRefreshTimer.Tick += async (_, _) =>
        {
            if (TwitchAccount is not null && DateTimeOffset.UtcNow >= nextChannelRefresh)
            {
                await RefreshChannelAsync(CancellationToken.None);
            }
        };
        channelRefreshTimer.Start();
        localization.LanguageChanged += (_, _) =>
        {
            OnPropertyChanged(nameof(Settings));
            OnPropertyChanged(nameof(TwitchDisplayName));
            OnPropertyChanged(nameof(SteamDisplayName));
            OnPropertyChanged(nameof(CategoryDisplayName));
            OnPropertyChanged(nameof(GameDisplayName));
            OnPropertyChanged(nameof(CurrentGameCoverUrl));
            OnPropertyChanged(nameof(GameStateDisplayName));
            OnPropertyChanged(nameof(MonitoringDisplayName));
            OnPropertyChanged(nameof(PendingSwitchDisplay));
        };
        Games.CollectionChanged += (_, _) => OnPropertyChanged(nameof(Games));
    }

    public async Task InitializeAsync(CancellationToken cancellationToken)
    {
        try
        {
            Settings = await settingsStore.LoadAsync(cancellationToken);
            settingsLoaded = true;
            themeService.SetTheme(Settings.Theme);
            SuccessfulSwitchCount = Settings.SuccessfulSwitchCount;
            loadedStartWithWindows = Settings.StartWithWindows;
            var switchingDefaultsUpdated = false;
            foreach (var mapping in Settings.CategoryMappings.Where(mapping => !mapping.AutomaticSwitchingEnabled))
            {
                mapping.AutomaticSwitchingEnabled = true;
                switchingDefaultsUpdated = true;
            }
            foreach (var game in Settings.CustomGames.Where(game => !game.AutomaticSwitchingEnabled))
            {
                game.AutomaticSwitchingEnabled = true;
                switchingDefaultsUpdated = true;
            }
            if (switchingDefaultsUpdated)
            {
                await settingsStore.SaveAsync(Settings, cancellationToken);
            }
            if (Settings.Rules.Count == 0)
            {
                Settings.Rules = Enum.GetValues<GameEventKind>()
                    .Select(state => new SwitchRule { State = state }).ToList();
            }
            foreach (var rule in Settings.Rules.Where(rule => !rule.Enabled
                && rule.Action == CategoryAction.KeepCurrentCategory
                && string.IsNullOrWhiteSpace(rule.TargetCategoryId)))
            {
                rule.LiveOnly = false;
            }
            if (Settings.Language is "de" or "en")
            {
                localization.SetLanguage(Settings.Language);
            }
            OnPropertyChanged(nameof(Settings));
            OnPropertyChanged(nameof(SteamId));
            OnPropertyChanged(nameof(HasSteamAccount));
            OnPropertyChanged(nameof(SteamDisplayName));
            foreach (var entry in Settings.ActivityEntries.OrderByDescending(entry => entry.Timestamp).Take(200))
            {
                Activities.Add(entry);
            }
            if (switchingDefaultsUpdated)
            {
                Record("Settings", "Automatic category switching enabled by default for all existing games.");
            }
            await RefreshLibraryAsync(cancellationToken);
            await RefreshSteamAccountAsync(cancellationToken);
            if (!string.IsNullOrWhiteSpace(Settings.TwitchAccessToken))
            {
                TwitchAccount = await twitch.GetAccountAsync(Settings, cancellationToken);
                OnPropertyChanged(nameof(HasTwitchAccount));
                if (TwitchAccount is not null)
                {
                    await RefreshChannelAsync(cancellationToken);
                }
            }
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            ReportError("Initialization", ex);
        }
    }

    public async Task SaveSettingsAsync(CancellationToken cancellationToken)
    {
        try
        {
        Settings.MonitoringIntervalSeconds = Math.Clamp(Settings.MonitoringIntervalSeconds, 2, 60);
        Settings.ExitGraceSeconds = Math.Clamp(Settings.ExitGraceSeconds, 30, 600);
        if (Settings.TestMode)
        {
            Settings.AllowLiveWrites = false;
        }
        foreach (var game in Settings.CustomGames)
        {
            var mapping = Settings.CategoryMappings.FirstOrDefault(item => item.GameId == game.Id);
            if (mapping is null)
            {
                mapping = new CategoryMapping { GameId = game.Id };
                Settings.CategoryMappings.Add(mapping);
            }
            mapping.CategoryId = game.TwitchCategoryId ?? string.Empty;
            mapping.CategoryName = game.TwitchCategoryName ?? string.Empty;
            mapping.AutomaticSwitchingEnabled = game.AutomaticSwitchingEnabled;
        }
        if (Settings.StartWithWindows != loadedStartWithWindows)
        {
            StartupService.SetEnabled(Settings.StartWithWindows);
            loadedStartWithWindows = Settings.StartWithWindows;
        }
        await settingsStore.SaveAsync(Settings, cancellationToken);
        OnPropertyChanged(nameof(Settings));
        Record("Settings", "Settings saved.");
        if (HasSteamAccount && !string.IsNullOrWhiteSpace(Settings.SteamWebApiKey))
        {
            await RefreshSteamAccountAsync(cancellationToken);
        }
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            ReportError("Settings", ex);
        }
    }

    public async Task SetAutomaticSwitchingAsync(bool enabled, CancellationToken cancellationToken)
    {
        if (Settings.AutomaticSwitchingEnabled == enabled)
        {
            return;
        }

        Settings.AutomaticSwitchingEnabled = enabled;
        await settingsStore.SaveAsync(Settings, cancellationToken);
        OnPropertyChanged(nameof(Settings));
        Record("Automation", enabled ? "Automatic category switching enabled." : "Automatic category switching disabled.");

        if (!enabled)
        {
            CancelPendingDecision();
            return;
        }

        ReevaluateActiveGameRule(cancellationToken);
    }

    public async Task SetCategoryLockAsync(bool locked, CancellationToken cancellationToken)
    {
        if (Settings.CategoryLocked == locked)
        {
            return;
        }

        Settings.CategoryLocked = locked;
        if (locked)
        {
            CancelPendingDecision();
        }
        await settingsStore.SaveAsync(Settings, cancellationToken);
        OnPropertyChanged(nameof(Settings));
        Record("Twitch", locked ? "Current category locked." : "Current category unlocked.");

        if (!locked)
        {
            ReevaluateActiveGameRule(cancellationToken);
        }
    }

    private void ReevaluateActiveGameRule(CancellationToken fallbackToken)
    {
        if (!IsMonitoring || !Settings.AutomaticSwitchingEnabled || TwitchAccount is null
            || Settings.CategoryLocked || CurrentGame is null)
        {
            return;
        }

        var decisionState = GameState;
        if (GameState == GameEventKind.GameRunning)
        {
            var startRule = Settings.Rules.FirstOrDefault(rule => rule.State == GameEventKind.GameStarted);
            if (startRule is { Enabled: true, Action: not CategoryAction.KeepCurrentCategory })
            {
                decisionState = GameEventKind.GameStarted;
            }
        }

        if (!Settings.Rules.Any(rule => rule.State == decisionState && rule.Enabled))
        {
            return;
        }

        CancelPendingDecision();
        lastDecisionKey = null;
        decisionCancellation = CancellationTokenSource.CreateLinkedTokenSource(
            monitoringCancellation?.Token ?? fallbackToken);
        Record("Rules", $"Re-evaluating {decisionState} for the active game.");
        _ = RunDecisionAsync(decisionState, CurrentGame, decisionCancellation.Token);
    }

    public async Task ConnectTwitchAsync(CancellationToken cancellationToken)
    {
        if (IsBusy) return;
        IsBusy = true;
        try
        {
            TwitchAccount = await twitch.ConnectAsync(Settings, cancellationToken);
            OnPropertyChanged(nameof(HasTwitchAccount));
            if (TwitchAccount is not null)
            {
                await RefreshChannelAsync(cancellationToken);
                Record("Twitch", $"Connected as {TwitchAccount.DisplayName}.");
            }
        }
        catch (Exception ex) when (ex is not OperationCanceledException) { ReportError("Twitch connection", ex); }
        finally { IsBusy = false; }
    }

    public async Task DisconnectTwitchAsync(CancellationToken cancellationToken)
    {
        Settings.TwitchAccessToken = string.Empty;
        Settings.TwitchRefreshToken = string.Empty;
        TwitchAccount = null;
        TwitchChannel = null;
        OnPropertyChanged(nameof(HasTwitchAccount));
        await settingsStore.SaveAsync(Settings, cancellationToken);
        Record("Twitch", "Disconnected locally.");
    }

    public async Task ConnectSteamAsync(CancellationToken cancellationToken)
    {
        if (IsBusy) return;
        IsBusy = true;
        try
        {
            Settings.SteamId = await steam.ConnectAsync(cancellationToken);
            await settingsStore.SaveAsync(Settings, cancellationToken);
            OnPropertyChanged(nameof(SteamId));
            OnPropertyChanged(nameof(HasSteamAccount));
            OnPropertyChanged(nameof(SteamDisplayName));
            Record("Steam", $"SteamID {Settings.SteamId} linked.");
            await RefreshLibraryAsync(cancellationToken);
            await RefreshSteamAccountAsync(cancellationToken);
        }
        catch (Exception ex) when (ex is not OperationCanceledException) { ReportError("Steam connection", ex); }
        finally { IsBusy = false; }
    }

    public async Task DisconnectSteamAsync(CancellationToken cancellationToken)
    {
        Settings.SteamId = string.Empty;
        Settings.SteamWebApiKey = string.Empty;
        SteamAccount = null;
        await settingsStore.SaveAsync(Settings, cancellationToken);
        OnPropertyChanged(nameof(SteamId));
        OnPropertyChanged(nameof(HasSteamAccount));
        OnPropertyChanged(nameof(SteamDisplayName));
        Record("Steam", "Steam account unlinked locally.");
        await RefreshLibraryAsync(cancellationToken);
    }

    public async Task RefreshLibraryAsync(CancellationToken cancellationToken)
    {
        try
        {
            ReplaceLibrary(await steam.GetLibraryAsync(Settings, cancellationToken));
            Record("Steam", $"Library refreshed: {Games.Count} games.");
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            ReportError("Steam library", ex);
            try
            {
                ReplaceLibrary(await steam.GetLibraryAsync(new AppSettings(), cancellationToken));
                Record("Steam", $"Showing {Games.Count} locally installed games.");
            }
            catch (Exception localError) when (localError is not OperationCanceledException)
            {
                ReportError("Local Steam library", localError);
            }
        }
    }

    public async Task<bool> SaveGameCategoryMappingAsync(SteamGameSummary game, TwitchCategory category,
        bool automaticSwitchingEnabled, CancellationToken cancellationToken)
    {
        var mapping = Settings.CategoryMappings.FirstOrDefault(item => item.GameId == game.GameId);
        var isNewMapping = mapping is null;
        if (mapping is null)
        {
            mapping = new CategoryMapping { GameId = game.GameId };
        }

        var oldCategoryId = mapping.CategoryId;
        var oldCategoryName = mapping.CategoryName;
        var oldBoxArtUrl = mapping.BoxArtUrl;
        var oldAutomaticSwitchingEnabled = mapping.AutomaticSwitchingEnabled;
        mapping.CategoryId = category.Id;
        mapping.CategoryName = category.Name;
        mapping.BoxArtUrl = category.BoxArtUrl?.Replace("{width}", "300").Replace("{height}", "400");
        mapping.AutomaticSwitchingEnabled = automaticSwitchingEnabled;

        try
        {
            if (isNewMapping)
            {
                Settings.CategoryMappings.Add(mapping);
            }
            await settingsStore.SaveAsync(Settings, cancellationToken);
            var index = Games.IndexOf(game);
            if (index >= 0)
            {
                Games[index] = game with
                {
                    TwitchCategory = category.Name,
                    AutomaticSwitchingEnabled = automaticSwitchingEnabled,
                    CoverUrl = mapping.BoxArtUrl
                };
            }
            OnPropertyChanged(nameof(CurrentGameCoverUrl));
            Record("Mapping", $"Mapped {game.Name} to Twitch category {category.Name}.");
            if (automaticSwitchingEnabled && CurrentGame?.Id == game.GameId)
            {
                ReevaluateActiveGameRule(cancellationToken);
            }
            return true;
        }
        catch (OperationCanceledException)
        {
            RestoreMapping();
            throw;
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            RestoreMapping();
            ReportError("Game category mapping", ex);
            return false;
        }

        void RestoreMapping()
        {
            if (isNewMapping)
            {
                Settings.CategoryMappings.Remove(mapping);
                return;
            }
            mapping.CategoryId = oldCategoryId;
            mapping.CategoryName = oldCategoryName;
            mapping.BoxArtUrl = oldBoxArtUrl;
            mapping.AutomaticSwitchingEnabled = oldAutomaticSwitchingEnabled;
        }
    }

    private void ReplaceLibrary(IReadOnlyList<SteamGameSummary> library)
    {
        Games.Clear();
        foreach (var game in library)
        {
            var mapping = Settings.CategoryMappings.FirstOrDefault(item => item.GameId == game.GameId);
            Games.Add(game with
            {
                TwitchCategory = mapping?.CategoryName,
                    AutomaticSwitchingEnabled = mapping?.AutomaticSwitchingEnabled ?? true,
                    CoverUrl = mapping?.BoxArtUrl
            });
        }
        OnPropertyChanged(nameof(CurrentGameCoverUrl));
    }

    public async Task RefreshSteamAccountAsync(CancellationToken cancellationToken)
    {
        try
        {
            SteamAccount = await steam.GetAccountAsync(Settings, cancellationToken);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            ReportError("Steam profile", ex);
        }
    }

    public async Task RefreshChannelAsync(CancellationToken cancellationToken)
    {
        if (TwitchAccount is null) return;
        if (!await channelRefreshGate.WaitAsync(0, cancellationToken)) return;
        try
        {
            var account = TwitchAccount;
            if (account is null) return;
            var channel = await twitch.GetChannelAsync(Settings, account.UserId, cancellationToken);
            if (TwitchAccount?.UserId == account.UserId) TwitchChannel = channel;
            nextChannelRefresh = DateTimeOffset.UtcNow.AddMinutes(1);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            nextChannelRefresh = DateTimeOffset.UtcNow.AddMinutes(1);
            ReportError("Twitch channel", ex);
        }
        finally { channelRefreshGate.Release(); }
    }

    public async Task<IReadOnlyList<TwitchCategory>> SearchCategoriesAsync(string query, CancellationToken cancellationToken)
    {
        if (TwitchAccount is null)
        {
            Record("Twitch", "Connect Twitch before searching categories.");
            return [];
        }
        try
        {
            return await twitch.SearchCategoriesAsync(Settings, query, cancellationToken);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            ReportError("Category search", ex);
            return [];
        }
    }

    public async Task SetManualCategoryAsync(TwitchCategory category, CancellationToken cancellationToken)
    {
        if (TwitchAccount is null)
        {
            Record("Twitch", "Connect Twitch before changing a category.");
            return;
        }
        if (Settings.TestMode || !Settings.AllowLiveWrites)
        {
            Record("Preview", $"Would set category to {category.Name}; no request sent.");
            return;
        }
        try
        {
            Settings.CategoryLocked = true;
            CancelPendingDecision();
            OnPropertyChanged(nameof(Settings));
            await settingsStore.SaveAsync(Settings, cancellationToken);
            await categoryWriteGate.WaitAsync(cancellationToken);
            try
            {
                var oldCategory = TwitchChannel?.CategoryId;
                await twitch.SetCategoryAsync(Settings, TwitchAccount.UserId, category.Id, cancellationToken);
                previousCategoryId = oldCategory;
                SuccessfulSwitchCount++;
                Settings.SuccessfulSwitchCount = SuccessfulSwitchCount;
                GameState = GameEventKind.ManualOverride;
                Record("Twitch", $"Manually set category to {category.Name}.");
                await RefreshChannelAsync(cancellationToken);
            }
            finally { categoryWriteGate.Release(); }
        }
        catch (Exception ex) when (ex is not OperationCanceledException) { ReportError("Manual category change", ex); }
    }

    public void StartMonitoring()
    {
        if (IsMonitoring) return;
        stateMachine.Reset();
        pendingExitUntil = null;
        unknownExitActive = false;
        monitoringCancellation = new CancellationTokenSource();
        IsMonitoring = true;
        Settings.MonitoringEnabled = true;
        Record("Monitoring", "Game monitoring started.");
        _ = MonitorAsync(monitoringCancellation.Token);
    }

    public void StopMonitoring()
    {
        CancelPendingDecision();
        monitoringCancellation?.Cancel();
        monitoringCancellation?.Dispose();
        monitoringCancellation = null;
        IsMonitoring = false;
        Settings.MonitoringEnabled = false;
        CurrentGame = null;
        GameState = GameEventKind.NoGameRunning;
        unknownExitActive = false;
        Record("Monitoring", "Game monitoring stopped.");
    }

    private async Task MonitorAsync(CancellationToken cancellationToken)
    {
        try
        {
            await DetectAndHandleGamesAsync(cancellationToken);
            using var timer = new PeriodicTimer(TimeSpan.FromSeconds(Math.Clamp(Settings.MonitoringIntervalSeconds, 2, 60)));
            while (await timer.WaitForNextTickAsync(cancellationToken))
            {
                await DetectAndHandleGamesAsync(cancellationToken);
            }
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested) { }
        catch (Exception ex)
        {
            ReportError("Monitoring", ex);
            IsMonitoring = false;
            Settings.MonitoringEnabled = false;
        }
    }

    private async Task DetectAndHandleGamesAsync(CancellationToken cancellationToken)
    {
        var steamGames = Games.ToArray();
        var customGames = Settings.CustomGames.ToArray();
        var detected = await Task.Run(() => detector.Detect(steamGames, customGames, cancellationToken), cancellationToken);
        await HandleDetectionAsync(detected, cancellationToken);
    }

    private async Task HandleDetectionAsync(IReadOnlyList<DetectedGame> detected, CancellationToken cancellationToken)
    {
        var oldState = GameState;
        var oldGameId = CurrentGame?.Id;
        var state = stateMachine.Evaluate(detected);
        if (state == GameEventKind.UnknownGameExit)
        {
            pendingExitUntil = DateTimeOffset.UtcNow.AddSeconds(Math.Max(30, Settings.ExitGraceSeconds));
            unknownExitActive = true;
            state = GameEventKind.WaitingForRestart;
            Record("Protection", "Game ended unexpectedly or could not be classified; category retained.");
        }
        else if (detected.Count > 0)
        {
            pendingExitUntil = null;
            unknownExitActive = false;
        }
        else if (pendingExitUntil is not null && DateTimeOffset.UtcNow < pendingExitUntil)
        {
            state = GameEventKind.WaitingForRestart;
        }
        else if (pendingExitUntil is not null)
        {
            pendingExitUntil = null;
            unknownExitActive = false;
            state = GameEventKind.NoGameRunning;
            Record("Protection", "No game was detected after the restart grace period; no-game behavior may now run.");
        }
        else if (unknownExitActive)
        {
            unknownExitActive = false;
            state = GameEventKind.NoGameRunning;
        }

        CurrentGame = detected.Count == 1 ? detected[0] : null;
        GameState = state;
        var sameGameContinuing = oldState is GameEventKind.GameStarted or GameEventKind.GameSwitched
            && state == GameEventKind.GameRunning && CurrentGame?.Id == oldGameId;
        if ((state != oldState || CurrentGame?.Id != oldGameId) && !sameGameContinuing)
        {
            CancelPendingDecision();
            lastDecisionKey = null;
            if (state != GameEventKind.GameRunning)
            {
                Record("Game", state.ToString());
            }
        }
        if (state == GameEventKind.WaitingForRestart || detected.Count > 1)
        {
            return;
        }
        if (state == GameEventKind.GameRunning && pendingSwitchAt is not null)
        {
            return;
        }
        if (TwitchAccount is not null && DateTimeOffset.UtcNow >= nextChannelRefresh)
        {
            await RefreshChannelAsync(cancellationToken);
        }
        if (Settings.Rules.Any(rule => rule.State == state && rule.Enabled))
        {
            decisionCancellation ??= CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
            _ = RunDecisionAsync(state, CurrentGame, decisionCancellation.Token);
        }
    }

    private async Task RunDecisionAsync(GameEventKind state, DetectedGame? game, CancellationToken cancellationToken)
    {
        try
        {
            await ApplyRuleAsync(state, game, cancellationToken);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested) { }
        catch (Exception ex) { ReportError("Rule evaluation", ex); }
    }

    private void CancelPendingDecision()
    {
        decisionCancellation?.Cancel();
        decisionCancellation?.Dispose();
        decisionCancellation = null;
        pendingSwitchAt = null;
        countdownTimer.Stop();
        OnPropertyChanged(nameof(PendingSwitchDisplay));
    }

    private async Task ApplyRuleAsync(GameEventKind state, DetectedGame? game, CancellationToken cancellationToken)
    {
        if (!Settings.AutomaticSwitchingEnabled || Settings.CategoryLocked || TwitchAccount is null)
        {
            return;
        }
        var rule = Settings.Rules.FirstOrDefault(item => item.State == state && item.Enabled);
        if (rule is null || rule.Action == CategoryAction.KeepCurrentCategory || (rule.LiveOnly && TwitchChannel?.IsLive != true))
        {
            return;
        }
        var decisionKey = $"{state}:{game?.Id}:{rule.Action}:{rule.TargetCategoryId}";
        if (decisionKey == lastDecisionKey) return;
        lastDecisionKey = decisionKey;
        if (rule.DelaySeconds > 0)
        {
            var deadline = DateTimeOffset.UtcNow.AddSeconds(Math.Clamp(rule.DelaySeconds, 0, 3600));
            pendingSwitchAt = deadline;
            countdownTimer.Start();
            OnPropertyChanged(nameof(PendingSwitchDisplay));
            try
            {
                await Task.Delay(TimeSpan.FromSeconds(Math.Clamp(rule.DelaySeconds, 0, 3600)), cancellationToken);
            }
            finally
            {
                if (pendingSwitchAt == deadline)
                {
                    pendingSwitchAt = null;
                    countdownTimer.Stop();
                    OnPropertyChanged(nameof(PendingSwitchDisplay));
                }
            }
            if ((GameState != state && !(state is GameEventKind.GameStarted or GameEventKind.GameSwitched
                && GameState == GameEventKind.GameRunning))
                || CurrentGame?.Id != game?.Id || Settings.CategoryLocked || !Settings.AutomaticSwitchingEnabled)
            {
                lastDecisionKey = null;
                return;
            }
        }

        if (rule.Action == CategoryAction.PauseAutomaticSwitching)
        {
            Settings.AutomaticSwitchingEnabled = false;
            await settingsStore.SaveAsync(Settings, cancellationToken);
            Record("Rules", "Automatic switching paused by rule.");
            return;
        }
        if (rule.Action == CategoryAction.AskForConfirmation)
        {
            if (string.IsNullOrWhiteSpace(rule.TargetCategoryId))
            {
                Record("Rules", "Confirmation rule has no target category ID.");
                return;
            }
            if (Settings.TestMode || !Settings.AllowLiveWrites)
            {
                Record("Preview", $"Would request confirmation for category ID {rule.TargetCategoryId}; no request sent.");
                return;
            }
            var answer = System.Windows.MessageBox.Show(
                $"Set Twitch category to {rule.TargetCategoryName ?? rule.TargetCategoryId}?",
                "TwitchCategorySwitcher", System.Windows.MessageBoxButton.YesNo,
                System.Windows.MessageBoxImage.Question);
            if (answer != System.Windows.MessageBoxResult.Yes || cancellationToken.IsCancellationRequested
                || Settings.CategoryLocked || CurrentGame?.Id != game?.Id)
            {
                return;
            }
        }
        var detectedGameMapping = rule.Action == CategoryAction.UseDetectedGameCategory && game is not null
            ? Settings.CategoryMappings.FirstOrDefault(mapping => mapping.GameId == game.Id)
            : null;
        var categoryId = rule.Action switch
        {
            CategoryAction.SetSpecificCategory => rule.TargetCategoryId,
            CategoryAction.AskForConfirmation => rule.TargetCategoryId,
            CategoryAction.RestorePreviousCategory => previousCategoryId,
            CategoryAction.UseDetectedGameCategory when game is not null =>
                detectedGameMapping is { AutomaticSwitchingEnabled: true } ? detectedGameMapping.CategoryId : null,
            _ => null
        };
        if (string.IsNullOrWhiteSpace(categoryId))
        {
            if (rule.Action == CategoryAction.UseDetectedGameCategory && game is not null)
            {
                var reason = detectedGameMapping is null || string.IsNullOrWhiteSpace(detectedGameMapping.CategoryId)
                    ? $"No Twitch category is assigned to {game.Name}."
                    : $"Automatic switching is disabled for {game.Name}.";
                Record("Rules", $"{reason} Current category retained.");
            }
            return;
        }
        if (categoryId == TwitchChannel?.CategoryId)
        {
            return;
        }
        if (Settings.TestMode || !Settings.AllowLiveWrites)
        {
            Record("Preview", $"Would set Twitch category ID {categoryId} for {state}; no request sent.");
            return;
        }
        try
        {
            await categoryWriteGate.WaitAsync(cancellationToken);
            try
            {
                if (Settings.CategoryLocked || !Settings.AutomaticSwitchingEnabled || cancellationToken.IsCancellationRequested)
                {
                    return;
                }
                var oldCategory = TwitchChannel?.CategoryId;
                await twitch.SetCategoryAsync(Settings, TwitchAccount.UserId, categoryId, cancellationToken);
                previousCategoryId = oldCategory;
                SuccessfulSwitchCount++;
                Settings.SuccessfulSwitchCount = SuccessfulSwitchCount;
                Record("Twitch", $"Category changed to ID {categoryId}.");
                await RefreshChannelAsync(cancellationToken);
            }
            finally { categoryWriteGate.Release(); }
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            lastDecisionKey = null;
            ReportError("Category change", ex);
        }
    }

    public void Record(string kind, string message)
    {
        StatusMessage = message;
        var entry = new ActivityEntry(DateTimeOffset.Now, kind, message);
        Activities.Insert(0, entry);
        OnPropertyChanged(nameof(RecentActivities));
        ActivityAdded?.Invoke(this, entry);
        while (Activities.Count > 200) Activities.RemoveAt(Activities.Count - 1);
        Settings.ActivityEntries = Activities.ToList();
        if (settingsLoaded) _ = PersistActivityAsync();
    }

    public async Task ClearActivityAsync(CancellationToken cancellationToken)
    {
        Activities.Clear();
        OnPropertyChanged(nameof(RecentActivities));
        Settings.ActivityEntries.Clear();
        StatusMessage = "Activity log cleared.";
        await settingsStore.SaveAsync(Settings, cancellationToken);
    }

    private async Task PersistActivityAsync()
    {
        try { await settingsStore.SaveAsync(Settings, CancellationToken.None); }
        catch { StatusMessage = "Activity could not be saved."; }
    }

    private void ReportError(string operation, Exception exception)
    {
        // Never include HTTP bodies, request URIs, tokens or API keys in the activity log.
        var detail = exception switch
        {
            System.Security.Cryptography.CryptographicException => "Encrypted settings could not be read for this Windows user.",
            System.Net.Http.HttpRequestException => "Network or API request failed. Check the connection and account settings.",
            InvalidOperationException => exception.Message,
            _ => exception.GetType().Name
        };
        Record("Error", $"{operation} failed: {detail}");
    }

    public void Dispose()
    {
        channelRefreshTimer.Stop();
        countdownTimer.Stop();
        StopMonitoring();
    }
}
