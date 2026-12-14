# Entwicklungsplan: TwitchCategorySwitcher

Die Phasen 1–11 sind zur selbstständigen Umsetzung freigegeben. Der Status beschreibt den technischen Stand; praktische Prüfungen übernimmt der Nutzer. Phase 12 (Installer und öffentliche Veröffentlichung) ist ausgeschlossen.

| Phase | Ziel und überprüfbares Kriterium | Stand |
| --- | --- | --- |
| 0 – Einrichtung | Bestehendes WPF-Projekt, Regeln, SDK und Build-Verfahren dokumentiert; initialer Build erfolgreich. | Erledigt. |
| 1 – Architektur und UI | MVVM/DI, navigierbare Seiten, zentrale Dark-Styles, skalierbares Hauptfenster; Build erfolgreich. | Implementiert; neun Seiten einschließlich Verhalten; GUI-Prüfung offen. |
| 2 – Einstellungen | Versionierte lokale Einstellungen und DPAPI-Speicherung; bei ungültigen Daten sicherer Ausgangszustand. | Implementiert; Neustartprüfung offen. |
| 3 – Twitch | PKCE-Browseranmeldung, Token-Erneuerung, Kanal-/Live-Status, Kategoriesuche und geschützter Schreibaufruf. | Implementiert; Kontoprüfung offen. |
| 4 – Steam | OpenID-Anmeldung, lokale Installationen und optionale Web-API-Bibliothek/Profile. | Implementiert; Bibliothek zeigt Twitch-Kategoriebilder und Steam-Bild-Fallbacks; Key-/Profilprüfung offen. |
| 5 – Erkennung | Prozesspfade für Steam- und eigene Spiele lesen; mehrere Spiele und Neustarts erkennen. | Implementiert; praktische Zuordnungsprüfung offen. |
| 6 – Absturzschutz | Unbekanntes Ende hält Kategorie während Schutzfrist; Neustart hebt Wartezustand auf. | Auf der Seite „Verhalten“ wählbare Standardkategorie und Wartezeit (30–600 Sekunden); nach Ablauf greift die Regel ohne weitere Verzögerung, ein erkannter Neustart bricht sie ab. Reale Crash-Szenarien offen. |
| 7 – Regeln | Aktivierung, Verzögerung, Aktion, Ziel-ID und Live-Bedingung je beobachtbarem Zustand; Testmodus sendet keine Schreibanfrage. | Für beobachtbare Zustände implementiert; nicht unterscheidbare Ereignisse gesperrt. Steam-Bibliothek kann hoch passende Twitch-Cover automatisch zuordnen, ohne Kategorienwechsel zu aktivieren. |
| 8 – Manuelle Steuerung | Eigene EXE-Dateien, Kategoriezuordnungen, Favoriten, Sperre und Pause pflegbar. | Implementiert; eigene Spiele sind auch direkt als gleich große Karten in der Bibliothek erreichbar und unterstützen lokale Thumbnails; praktische Prüfung offen. |
| 9 – Tray und Autostart | Tray-Menü, Benachrichtigungen und optionaler HKCU-Autostart; sauberes Beenden. | Implementiert; Windows-Prüfung offen. |
| 10 – Lokalisierung/Design | Deutsche und englische Ressourcen, zentrale Styles, konsistente Texte und Layouts. | Weitgehend implementiert; einige Laufzeitmeldungen bleiben englisch, Layoutprüfung offen. |
| 11 – Stabilität/Performance | Keine heiße Dauerschleife, abbrechbare Überwachung, sichere Schreibfreigabe; Build ohne Fehler. | Statisch geprüft; Tests und Laufzeitmessungen auf Nutzeranweisung nicht ausgeführt. |
| 12 – Installer/Release | Installer, Installation/Deinstallation und Veröffentlichung. | Ausgeschlossen; nur self-contained `Build/`. |

## Nächste Validierung durch den Nutzer

Zuerst Start, Navigation, Sprachwechsel und Speichern prüfen. Danach lokale Steam-Bibliothek und Spielerkennung mit Testmodus prüfen. Kontoanmeldungen und API-Key getrennt einrichten; echte Twitch-Schreibaktionen erst nach bewusster Deaktivierung des Testmodus und eigener Freigabe prüfen. Beobachtungen und konkrete Fehlermeldungen für Korrekturen zurückmelden.
