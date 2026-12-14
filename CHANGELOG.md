# Changelog

## 1.0.0 - 2026-12-14

- Englisch ist jetzt die Standardsprache für neue Installationen und neue Einstellungsprofile; Deutsch kann weiterhin in den Einstellungen ausgewählt werden.
- Automatischer Kategorienwechsel ist für Steam-Spiele und eigene Spiele standardmäßig aktiviert. Bisher gespeicherte deaktivierte Spielzuordnungen sowie eigene Spiele werden beim Start einmalig auf „Ein“ gesetzt; neue automatische Cover-Zuordnungen starten ebenfalls mit aktivierter Automatik.
- Der Spielmonitor führt beim Aktivieren sofort eine Erkennung aus und wartet nicht erst das nächste Polling-Intervall ab. Steam-Spiele können zusätzlich anhand eines eindeutigen Prozessnamens erkannt werden, wenn Windows den EXE-Pfad nicht freigibt.
- Wird die automatische Zuordnung für ein bereits laufendes Steam-Spiel aktiviert und gespeichert, wertet die App dessen Startregel sofort erneut aus.
- Das Entsperren der aktuellen Twitch-Kategorie wertet bei aktivem Monitoring die Regel für das laufende Spiel erneut aus. Fehlende Zuordnungen oder eine für das Spiel deaktivierte Automatik werden im Aktivitätsprotokoll erklärt.
- Steam-Bibliothek: Für jedes Steam-Spiel kann jetzt über „Zuordnen“ eine Twitch-Kategorie gesucht und dauerhaft gespeichert werden. Die Zuordnung kann automatische Wechsel für dieses Spiel aktivieren und ändert den Kanal nicht unmittelbar.
- Im Dashboard kann die aktuelle Twitch-Kategorie gesucht, ausgewählt und direkt gesetzt werden. Die manuelle Änderung verwendet den vorhandenen Testmodus- und Schreibschutzpfad und aktiviert die Kategoriesperre bei einer echten Änderung.
- Das Aktivieren automatischer Kategorienwechsel wertet eine bereits laufende Spielerkennung erneut aus. Wenn bei „Erkannte Spielkategorie verwenden“ keine aktive Twitch-Zuordnung für das Spiel existiert, wird dies im Aktivitätsprotokoll angezeigt.
- Der feste Kopfbereich zeigt jetzt auf allen Seiten Twitchs zuletzt gemeldete Kategorie an. Der Kanalstatus wird nach Verbindung sofort und danach etwa jede Minute aktualisiert, auch wenn das Spielmonitoring pausiert.
- Eigene Spiele werden zusätzlich anhand des normalisierten Prozessnamens erkannt, wenn Windows einen abweichenden Prozesspfad meldet. Twitch-Kategorien können offline gesetzt werden; der Testmodus blockiert weiterhin echte Schreibzugriffe.
- Eigene Spiele werden in der Bibliothek jetzt als gleich große Karten wie Steam-Spiele angezeigt. Die Kategoriesuche bleibt ausschließlich im Tab „Eigene Spiele“. Pro Spiel kann ein Bild als Thumbnail ausgewählt und in den lokalen App-Daten gespeichert werden.
- Standardkategorie und einstellbare Absturzwartezeit (30–600 Sekunden) liegen jetzt auf einer eigenen Seite „Verhalten“ in der Navigation. Die Wechselregeln zeigen weiterhin die übrigen zustandsbezogenen Regeln und enthalten keine separate No-Game-Konfiguration.
- Die Standardkategorie lässt sich in „Verhalten“ per Twitch-Suche wählen und automatisch setzen. Ein Neustart während der Wartezeit bricht den Rückwechsel ab; ein eigener Speichern-Button übernimmt die Werte. Die Regel kann auch offline greifen.
- Steam-Seite heißt jetzt „Bibliothek“. Der separate untere Kategorie-Zuordnungsbereich und seine funktionslosen Spielknöpfe wurden entfernt; eigene Spiele lassen sich jetzt direkt in der Bibliothek hinzufügen, suchen, zuordnen und entfernen.
- Bibliothekskarten zeigen Twitch-Kategoriebilder im passenden Hochformat. Steam-Icons aus `GetOwnedGames` und Steam-App-Bilder dienen als Fallback, damit unzugeordnete Titel weiterhin ein Bild erhalten.
- Steam-API-Antworten mit `include_appinfo=true` werden jetzt auch für Icon-Hashes ausgewertet; die Kategoriesuche eigener Spiele verwendet den eingegebenen Suchtext.
- Jedes eigene Spiel hat ein eigenes Twitch-Kategoriesuchfeld; Treffer werden in seinem Dropdown angezeigt und können dort gespeichert werden.
- Steam-Spielkarten verwenden ein klares Symbol statt niedrig aufgelöster Twitch-Cover.
- Eigene Spiele aktualisieren sich nach dem Hinzufügen sofort durch ObservableCollection; Twitch-Kategorien lassen sich je Spiel suchen, im Dropdown auswählen und speichern.
- Cover-Suche prüft nun pro Klick alle noch unzugeordneten Spiele erneut, statt nach 50 Titeln zu stoppen oder erfolglose Titel bis zum Neustart auszulassen. Bereich und Schaltfläche heißen „Cover finden“.
- Cover-Suche verarbeitet nun bis zu 50 noch nicht zugeordnete Spiele pro Klick und legt hoch passende Twitch-Kategorien automatisch an. Neue Zuordnungen aktivieren standardmäßig den automatischen Kategorienwechsel.
- Steam-Bibliothek kann auf Nutzerklick pro Durchgang bis zu zehn unzugeordnete Spiele nach exakt passenden Twitch-Covern durchsuchen und Vorschläge zur einzelnen Bestätigung anzeigen. Zugeordnete Spiele verwenden standardmäßig die aktive Automatik.
- Aktions-Dropdown zeigt den lesbaren, lokalisierten Namen statt des C#-Datensatztexts.
- Umschaltbares helles und dunkles Farbschema mit gespeicherter Auswahl ergänzt.
- Bereitgestelltes Icon für EXE, Fenster und Tray sowie Logo für die Seitenleiste eingebunden.
- Dropdown-Felder und Auswahllisten erhalten ein durchgehend dunkles Design mit lesbaren Texten und klarer Hervorhebung; Seitenüberschriften verwenden explizit die helle Textfarbe.
- Bestehendes .NET-10-WPF-Projekt um MVVM, Dependency Injection, acht navigierbare Ansichten und ein zentrales Dark Theme mit deutschen und englischen Ressourcen erweitert.
- DPAPI-geschützte, versionierte Einstellungen mit Regeln, Zuordnungen, Favoriten und Aktivitätsprotokoll ergänzt.
- Twitch-Login über OAuth Authorization Code mit PKCE, Token-Erneuerung, Helix-Kategorieabfrage und geschützte Kategorieänderung integriert. Testmodus und zusätzliche Schreibfreigabe sind standardmäßig sicher gesetzt.
- Steam-OpenID-Anmeldung, lokale Manifest-Erkennung sowie optionale Spielebibliothek und Profilabfrage über die Web API ergänzt.
- Lesende Spielerkennung für Steam-Installationen und eigene EXE-Dateien, Zustandsmaschine, Schutzfrist nach unbekanntem Ende und konfigurierbare Regeln implementiert.
- Kategoriezuordnung, Favoriten, manuelle Änderung mit Kategoriensperre, Tray-Menü, Benachrichtigungen und optionalen Windows-Autostart ergänzt.
- `Build.bat` publiziert erst in einen Staging-Ordner und ersetzt `Build/` nach erfolgreichem self-contained Windows-x64-Publish. Auf aktuelle Nutzeranweisung werden keine Tests ausgeführt.
- Technische Grenzen dokumentiert: Prozessende erlaubt keine sichere Crash-Klassifizierung; einige Ereignisse sind daher in der Regelansicht als nicht automatisch verfügbar gekennzeichnet. Praktische Konto-, UI- und Spielprüfungen stehen aus.

Erstveröffentlichung als self-contained Windows-x64-Build. Es wird kein Installer bereitgestellt.
