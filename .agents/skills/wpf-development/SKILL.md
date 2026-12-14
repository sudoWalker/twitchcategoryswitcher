---
name: wpf-development
description: Plan or implement WPF views and MVVM structure in TwitchCategorySwitcher after the user releases the relevant phase. Use for XAML, ViewModels, binding, navigation, and UI responsiveness; skip for API-only or build-only work.
---

# WPF development

- Start from the existing `TwitchCategorySwitcher.csproj`, `App.xaml`, and `MainWindow.xaml`; do not create a second application project.
- Before implementation, confirm the relevant roadmap phase is explicitly released. Keep views and ViewModels separate, and introduce `CommunityToolkit.Mvvm` and DI only as required by the approved work.
- Centralize reusable colors, styles, and controls. Account for small windows and German/English text lengths; keep long I/O off the UI thread.
- Check bindings and XAML with `dotnet build`, then provide concrete manual UI checks for the user. Do not start the application yourself.
