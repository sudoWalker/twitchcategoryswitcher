---
name: build-and-test
description: Verify completed TwitchCategorySwitcher programming tasks and produce the required self-contained Windows x64 release. Use after code changes or when the user requests a build; skip for planning-only tasks unless a build is explicitly requested.
---

# Build and test

- Use `Build.bat` from the project root. It builds Release, skips tests under the current user instruction, publishes `win-x64` self-contained to staging, validates key files, and only then replaces `Build/`.
- If a build, test, or publish step fails, repair it before calling the programming task complete. Preserve the previous working `Build/` and never terminate a running EXE to force replacement.
- Verify `Build/TwitchCategorySwitcher.exe` and runtime/WPF dependencies after success. Report the full EXE path, build result, skipped tests, and exact manual checks the user should perform.
- Do not launch the application or conduct interactive GUI tests.
