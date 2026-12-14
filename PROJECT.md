# TwitchCategorySwitcher

## Zweck

Windows-x64-Anwendung, die die Twitch-Kategorie anhand lokal erkannter Spiele nach Regeln des Nutzers ändern kann. Sie startet oder beendet niemals einen Stream. Der Testmodus ist standardmäßig aktiv; echte Kategorieänderungen erfordern zusätzlich eine Freigabe in den Einstellungen.

## Architektur und Daten

Das vorhandene .NET-10-WPF-Projekt nutzt MVVM (`CommunityToolkit.Mvvm`) und Dependency Injection. `AppCoordinator` verbindet Views und ViewModels mit `TwitchService`, `SteamService`, `GameDetectionService` und `GameStateMachine`. `Models/` enthält Einstellungen und Zustände, `Interfaces/` die Dienstverträge. `Themes/`, `Resources/`, `Controls/` und `Localization/` enthalten geteilte UI-Ressourcen.

Einstellungen, Tokens, API-Key, Regeln und Aktivitäten werden als ein mit Windows DPAPI für den aktuellen Benutzer verschlüsseltes Dokument unter `%APPDATA%\TwitchCategorySwitcher\settings.dat` gespeichert. Der optionale Autostart verwendet einen HKCU-Run-Eintrag.

## Externe Schnittstellen

- Twitch: OAuth Authorization Code mit PKCE über den Systembrowser und lokalen HTTP-Rückruf, Scope `channel:manage:broadcast`, Helix-Benutzer/Kanal/Stream/Kategoriesuche sowie `PATCH /helix/channels`. Token werden bei 401 erneuert. In der Twitch-Entwicklerkonsole sind Client ID und exakt `http://localhost:17642/twitch/` als Redirect URI einzurichten.
- Die Kopfzeile zeigt die zuletzt von Twitch gemeldete Kategorie auf allen Seiten; bei verbundenem Konto wird sie ungefähr minütlich aktualisiert, unabhängig vom Spielmonitoring.
- Steam: OpenID 2.0 im Systembrowser mit lokalem Rückruf und Anbieterprüfung. Lokale `appmanifest_*.acf`-Dateien funktionieren ohne Anmeldung; mit eigenem Web-API-Key sind `IPlayerService/GetOwnedGames` und `ISteamUser/GetPlayerSummaries` vorgesehen.
- Erkennung: lesender Vergleich laufender Prozesspfade mit Steam-Installationsordnern und ausgewählten EXE-Dateien eigener Spiele; eigene Spiele haben zusätzlich einen normalisierten Prozessnamen-Fallback. Keine Injection, Prozessmanipulation oder Passworteingabe.

## Sicherheitslogik und Grenzen

Monitoring startet nur per Nutzeraktion. Auf der Seite „Verhalten“ kann eine Standardkategorie und die Wartezeit nach einem unbekannten Prozessende (30–600 Sekunden) eingestellt werden. Während `Waiting for Restart` bleibt die bisherige Kategorie gesetzt; wird danach weiterhin kein Spiel erkannt, greift die aktivierte Standardkategorie ohne zusätzliche Verzögerung. Ein erkanntes Spiel während der Wartezeit bricht den Rückwechsel ab. Twitch erlaubt Kategorieänderungen auch offline; der lokale Testmodus verhindert weiterhin echte Schreibzugriffe. Mehrere gleichzeitig erkannte Spiele lösen keinen automatischen Kategorienwechsel aus. Wechselregeln sind standardmäßig deaktiviert. Eine manuelle Änderung aktiviert die Kategoriensperre.

Ein fremder Prozess erlaubt keine zuverlässige Unterscheidung zwischen regulärem Ende und Absturz. Zustände wie `Game Crashed`, `Game Minimized` und Verbindungsabbrüche sind sichtbar, aber für automatische Regeln nicht freigeschaltet. Steam-Bibliothek und Profil können durch private Profile, API-Key-Berechtigungen oder Netzwerkfehler eingeschränkt sein. Browser-Login, API-Aktionen, GUI, Tray, Autostart, Spielidentifikation und Ressourcenverbrauch sind vom Nutzer praktisch zu prüfen; der Agent startet die EXE und Tests nicht.

Die Standardsprache ist Englisch; Deutsch ist in den Einstellungen weiterhin verfügbar. `Build.bat` erstellt einen self-contained Windows-x64-Release in `Build/`. Installer werden nicht erstellt. Öffentliche Releases erfolgen nur auf ausdrückliche Nutzeranweisung.
