using TwitchCategorySwitcher.Models;

namespace TwitchCategorySwitcher.Services;

public sealed class GameStateMachine
{
    private IReadOnlyList<DetectedGame> previous = [];

    public GameEventKind Evaluate(IReadOnlyList<DetectedGame> current)
    {
        GameEventKind state;
        if (current.Count > 1)
        {
            state = GameEventKind.MultipleGamesRunning;
        }
        else if (current.Count == 1 && previous.Count == 0)
        {
            state = GameEventKind.GameStarted;
        }
        else if (current.Count == 1 && previous.Count > 0
                 && previous.All(game => game.Id != current[0].Id))
        {
            state = GameEventKind.GameSwitched;
        }
        else if (current.Count == 1)
        {
            state = GameEventKind.GameRunning;
        }
        else if (previous.Count > 0)
        {
            // External process inspection does not reliably distinguish clean exit from crash.
            state = GameEventKind.UnknownGameExit;
        }
        else
        {
            state = GameEventKind.NoGameRunning;
        }

        previous = current.ToArray();
        return state;
    }

    public void Reset() => previous = [];
}
