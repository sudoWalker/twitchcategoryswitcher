---
name: state-machine
description: Design or verify TwitchCategorySwitcher game-state transitions and crash protection after phase approval. Use for process-end handling, restart detection, delays, concurrent games, and category-change decisions; skip for generic UI work.
---

# Game state and crash protection

- Define observable states, event inputs, transition priorities, and category actions before coding. Record the transition table with the approved implementation.
- Treat a crash or unknown process end as uncertain: retain the current category initially. A later change requires a user-defined rule and satisfied delay or confirmation condition.
- Resolve multiple running games, restart events, pause, and manual lock with explicit precedence. Never infer permission to start or stop a Twitch stream.
- Test transitions with synthetic events, including cancellation and reordered events. Keep live Twitch changes disabled in tests and development unless the user explicitly authorizes them.
