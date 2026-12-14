# Repository Guidelines

## Project Structure & Module Organization

Single-project WPF application targeting `net10.0-windows`. `TwitchCategorySwitcher.slnx` contains `TwitchCategorySwitcher.csproj`. `App.xaml.cs` composes services; `Services/` handles integrations and state, `ViewModels/` and `Views/` implement MVVM, `Models/` and `Interfaces/` define contracts, and `Themes/`, `Resources/`, `Controls/`, and `Localization/` provide shared UI. No test project exists. Treat `.vs/`, `bin/`, `obj/`, and `Build/` as generated output.

## Build, Test, and Development Commands

Run these commands from the repository root on Windows with the .NET 10 SDK:

- `dotnet restore TwitchCategorySwitcher.slnx` restores project dependencies.
- `dotnet build TwitchCategorySwitcher.slnx -c Release` compiles the WPF application and checks XAML.
- `Build.bat` builds and publishes a self-contained Windows x64 release to `Build/` without running tests.

No automated test project exists. Do not execute tests without a new instruction from the user.

## Coding Style & Naming Conventions

Follow the existing four-space indentation in C# and use consistent indentation in XAML. Keep C# types and public members in `PascalCase`, local variables and parameters in `camelCase`, and interfaces prefixed with `I`. Keep UI layout in XAML and event handling in its matching `.xaml.cs` file; move reusable behavior into separate C# classes. Nullable reference types and implicit usings are enabled in the project file. No repository-specific formatter or linter is configured; format touched code consistently before submitting it.

## Testing Guidelines

The user currently forbids unit, GUI, and practical function tests by the agent. Compile and inspect statically; hand over concrete manual checks to the user. If test execution is later authorized, name test files after the class under test and use descriptive method names.

## ShareX-Screenshots

Wenn der Nutzer „Screen“, „Screens“, „Screenshot“ oder „Screenshots“ erwähnt, unter `C:\Users\walke\Documents\ShareX` einschließlich aller Unterordner nach Bildern suchen. Nach Erstellungsdatum absteigend sortieren und die tatsächlichen Bildinhalte ansehen: bei „Screen“ das neueste Bild, bei „Screens“ standardmäßig die fünf neuesten, bei genannter Anzahl genau diese Anzahl. Die Bilder als Kontext der aktuellen Aufgabe verwenden; weder verändern noch löschen. Kein Desktopzugriff und keine GUI-Automatisierung dafür einsetzen. Bei Zugriffsfehlern den konkreten Fehler melden.

## Commit & Pull Request Guidelines

This directory has no Git history, so no established commit convention can be inferred. Use short, imperative subjects such as `Add category selection view`. Pull requests should explain the change, list build or test results, link relevant issues, and include screenshots for visible UI changes. Keep generated files and credentials out of commits.

## Automatischer ausführbarer Build

Nach jeder abgeschlossenen Programmieraufgabe muss ein aktueller, direkt ausführbarer Windows-Build im Projektordner erstellt werden.

### Build-Anforderungen

- Build-Konfiguration: Release
- Zielplattform: Windows x64
- Framework: .NET 10
- Self-contained Deployment; die Anwendung muss ohne installiertes .NET SDK ausführbar sein.
- Alle benötigten Abhängigkeiten müssen enthalten sein.
- Fester Ausgabeordner: `Build/` direkt im Projektverzeichnis.
- Bei jeder erfolgreichen Veröffentlichung den vorherigen Build ersetzen; keine veralteten Dateien in `Build/` belassen.
- `Build/` in `.gitignore` ausschließen.
- Das vorhandene WPF-Projekt mit `dotnet publish TwitchCategorySwitcher.csproj -c Release -r win-x64 --self-contained true` veröffentlichen. `Build.bat` übernimmt die sichere Bereitstellung im Ausgabeordner.

### Arbeitsablauf nach jeder Programmieraufgabe

1. Änderungen vollständig implementieren.
2. `dotnet build` ausführen.
3. Unit Tests auf ausdrückliche aktuelle Anweisung nicht ausführen.
4. Compilerfehler beheben.
5. Einen neuen Release-Build veröffentlichen.
6. EXE und notwendige Abhängigkeiten prüfen.
7. Den vollständigen Pfad zur ausführbaren EXE mitteilen.

### Wichtige Regeln

- Den letzten funktionierenden Build erst ersetzen, wenn der neue Build erfolgreich erstellt wurde.
- Die Anwendung niemals selbstständig starten; der Nutzer führt die Anwendung und alle interaktiven Tests aus.
- Falls eine laufende EXE das Ersetzen verhindert, den Nutzer informieren und keine Prozesse eigenständig beenden.
- Eine Programmieraufgabe ist erst nach erfolgreichem neuen ausführbaren Build abgeschlossen.
- `Build.bat` im Projektordner als wiederverwendbaren Einstieg für einen aktuellen Release-Build pflegen.

## Verbindlicher Projektumfang und Arbeitsweise

- Mit dem Nutzer auf Deutsch kommunizieren; Klassen, Methoden, Variablen und Dateien englisch benennen.
- Ausschließlich in `TwitchCategorySwitcher/` arbeiten. Andere Projekte, besonders Unreal- und TurboRC-Dateien, sowie globale Codex- und Systemeinstellungen nicht ändern. Für Änderungen außerhalb dieses Ordners vorher Zustimmung einholen.
- Vor jeder Änderung den betroffenen vorhandenen Code prüfen. Aufgaben vollständig umsetzen; keine funktionslosen Platzhalter oder Pseudocode abliefern. Wenn Code zur manuellen Übernahme nötig ist, vollständige Dateien liefern.
- Funktionierende Komponenten nur bei Bedarf ändern. Bestehende Projektdateien nicht ohne nachvollziehbaren Grund löschen; vor destruktiven Änderungen fragen.
- Größere Architekturentscheidungen in `PROJECT.md` oder einer gezielten Entscheidungsvorlage dokumentieren. Nur relevante Dateien lesen und Prüfungen nicht unnötig wiederholen.
- Die Phasen 1 bis 11 sind vom Nutzer zur selbstständigen Umsetzung freigegeben. Keine separate Phasenfreigabe mehr einholen; Phase 12 (Installer) bleibt ausgeschlossen. Öffentliche Releases nur auf ausdrückliche Nutzeranweisung erstellen.

## Technologie und Architektur

Visual Studio Community 2026, C#, WPF, .NET 10 LTS und Windows x64 sind die Zielumgebung. Die bestehende Solution weiterverwenden. Anwendungsteile modular nach MVVM mit `CommunityToolkit.Mvvm` und Dependency Injection pflegen. Asynchrone I/O mit `async`/`await` und bei abbrechbaren Aufgaben `CancellationToken` verwenden. `System.Text.Json` für JSON und Windows DPAPI für schützenswerte lokale Daten verwenden.

## Benutzeroberfläche

Eine moderne Dark-Mode-Oberfläche mit violetten Twitch-Akzenten und konsistenten, wiederverwendbaren Styles und Controls gestalten. XAML übersichtlich halten, unterschiedliche Fenstergrößen berücksichtigen und deutsche sowie englische Lokalisierung vorsehen. Animationen nur einsetzen, wenn sie einen klaren Nutzen haben und die Leistung nicht beeinträchtigen.

## Performance und Zuverlässigkeit

- UI-Thread nicht mit I/O oder längeren Berechnungen blockieren. Permanente Polling-Schleifen vermeiden; wenn Abfragen nötig sind, Intervalle und Zwischenspeicherung bewusst wählen.
- CPU- und RAM-Verbrauch während Streaming und Spielen gering halten. Netzwerkantworten sinnvoll cachen und abbrechbare Hintergrundarbeit mit `CancellationToken` beenden.
- Event-Abonnements und Ressourcen sauber freigeben, damit weder Memory Leaks noch doppelte Reaktionen entstehen.
- Bei unbekanntem Prozessende oder Absturz die bisherige Twitch-Kategorie zunächst beibehalten; keine unmittelbare Änderung aus einem unsicheren Zustand ableiten.

## Sicherheit und externe Schnittstellen

- Keine Zugangsdaten im Quellcode und keine Tokens oder API-Keys in Logs. Twitch- und Steam-Passwörter niemals in der Anwendung abfragen; offizielle Browser-Login-Verfahren nutzen.
- Sensible lokale Daten mit Windows DPAPI schützen. Keine DLL-Injection, Manipulation fremder Prozesse oder Administratorrechte im Normalbetrieb.
- Ausschließlich offiziell dokumentierte APIs nutzen und deren aktuelle Dokumentation vor der jeweiligen Implementierung prüfen. Netzwerkfehler und abgelaufene Tokens zuverlässig behandeln.
- Während der Entwicklung keine echte Twitch-Kategorie ohne ausdrückliche Zustimmung des Nutzers ändern. Der Testmodus darf keine Twitch-Änderung auslösen.

## Tests, manuelle Prüfung und Abschlussbericht

Nach relevanten Änderungen `dotnet build` ausführen, Compilerfehler beheben und nach jeder Programmieraufgabe den oben beschriebenen ausführbaren Release-Build erstellen. Bis auf neue Anweisung des Nutzers keine Unit Tests oder praktischen Funktionstests ausführen. Die grafische Anwendung nicht selbst starten, den Desktop nicht steuern und keine Browserfenster öffnen. Keine echten Twitch- oder Steam-Kontoaktionen durchführen. Der Nutzer übernimmt praktische Tests; nach Änderungen konkrete Testschritte und erwartetes Verhalten angeben. Keine Installer erstellen. Öffentliche Releases ausschließlich auf ausdrückliche Nutzeranweisung veröffentlichen.

Nach jeder abgeschlossenen Aufgabe auf Deutsch berichten: implementierte Änderungen, geänderte Dateien, Build-Status, Testergebnisse, bekannte Einschränkungen, erforderliche manuelle Schritte und eine empfohlene nächste Aufgabe. Bei Programmieraufgaben zusätzlich den vollständigen EXE-Pfad nennen.
