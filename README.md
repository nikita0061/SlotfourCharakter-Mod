# SlotFour · 0.2.0 Preview

Experimenteller vierter Charakter im Story-Modus von GTA V Legacy 1.0.3889.0 für Windows x64. Der Code erstellt einen separaten männlichen Freemode-Ped und übergibt die Steuerung mit CHANGE_PLAYER_PED. Beim Rückwechsel sucht er die ursprüngliche Figur über Handle und Modell. Der interne Story-Index bleibt der von GTA. Die Engine kann die ursprüngliche Figur entfernen oder weiter auf deren Daten zugreifen.

**Noch kein Ingame-Test.** Nur mit gesicherten Testspielständen offline ausprobieren. Vorab Autospeichern abschalten. Während SlotFour aktiv ist in der Nähe bleiben, keine Mission starten, nicht sterben, den Spielstand nicht laden oder in GTA speichern. Keine Skripte neu laden. Falls die Story-Figur fehlt oder der Wechsel hängen bleibt, ohne Speichern beenden und den Testspielstand ohne die Mod laden.

## Installation

1. Die alte SlotVier.asi aus dem Spielordner entfernen. Das alte INI-Gesicht wird nicht importiert.
2. [Script Hook V](https://www.dev-c.com/gtav/scripthookv/) mit ASI-Loader und [ScriptHookVDotNet v3.7.0-nightly.219](https://github.com/scripthookvdotnet/scripthookvdotnet-nightly/releases/tag/v3.7.0-nightly.219) gemäß Herstelleranleitung installieren. .NET Framework 4.8 erforderlich.
3. Den Ordner `scripts` aus dem Release-ZIP ins Spielverzeichnis kopieren. Für den ersten Test andere Charakterwechsler entfernen. Keine Abhängigkeit von anderen Gameplay-Mods.
4. Bei mehreren Rockstar-Profilen in `scripts/SlotFour.ini` unter `[Save]` mit `Directory=` den vollständigen Pfad zum gewünschten Profilordner setzen, z. B. `C:\Users\Name\Documents\Rockstar Games\GTA V\Profiles\1234ABCD`. Ohne Angabe wird genau ein achtstelliges Hex-Profil unter Dokumente erwartet.
5. Zur Deinstallation Spiel schließen, SlotFour.dll und SlotFour.ini entfernen. Den Profilordner separat sichern.

## Erster Test

- Mit einer Story-Figur zu Fuß auf einer freien Fläche starten. Etwa zwei Meter rechts neben der Figur freihalten.
- **Strg+J** öffnet die Liste. Mit **← / →** die tatsächlich geladene SGTA5-Datei anhand von Slot, lokaler Änderungszeit und Hash-Anfang wählen. **Enter** lädt das vorhandene XML oder legt für diese Revision ein neues an. **Rücktaste** bricht ab. Das Spiel meldet den geladenen Slot hier nicht verlässlich. Bei Unsicherheit abbrechen.
- **Strg+K** wechselt zur vierten Figur. Sofort mit **Strg+K** zurückwechseln. Figur, Kleidung, Gesundheit, Waffen und Geld kontrollieren. Für alle drei Story-Figuren wiederholen. Schlägt die Rückkehr fehl, Test abbrechen.
- **Strg+L** öffnet und schließt bei der vierten Figur den Editor. Mit Pfeiltasten Merkmale und Werte wählen. **Enter** speichert das XML. Der normale Rückwechsel speichert ebenfalls, sobald der Kopf fertig geladen ist.
- **Charakterrad** im freien Spiel offen halten, nach unten bewegen, auf den SlotFour-Hinweis achten und loslassen. Unten schaltet zur vierten Figur oder zurück zur Ausgangsfigur. Erst danach die übrigen Story-Figuren auswählen. Zum Abbruch vor dem Loslassen auf eine andere Richtung wechseln. Falls der Online-Dialog erscheint, abbrechen und `Wheel=false` setzen. Das schaltet die Mod-Integration aus und stellt das normale Rad inklusive Online-Feld wieder her. Strg+K bleibt verfügbar.

## XML und Spielstände

`scripts/SlotFour/Progress/<Profil>/<Slot>/<UTC-Ticks>_<SHA256>.xml` enthält Gesicht, Frisur, Gesundheit, Rüstung, Komponenten und Prop-Indizes der Freemode-Figur. Das Profil ist der SHA-256 des großgeschriebenen absoluten Profilordners ohne abschließenden Trenner (UTF-8). SGTA5-Dateien werden ausschließlich gelesen. Änderungen am Spielstand erzeugen einen anderen Schlüssel. XML wird über eine temporäre Datei ersetzt, die Vorgängerversion bleibt als .bak liegen. Bei Fehlern siehe `scripts/SlotFour/SlotFour.log`.

**Fortschritt mitnehmen** — Erst zur Story-Figur zurückkehren, dann regulär in GTA speichern. In derselben Sitzung mit Strg+J die neu geschriebene Revision auswählen. **Umschalt+Enter** kopiert das zuletzt gebundene Profil nur auf eine noch freie Revision. Enter allein beginnt dort neu. Existiert schon ein XML, wird es geladen. Die alte Revision bleibt getrennt. Nach einem Neustart oder erkannten Ladevorgang erneut binden. Ein übersehener Ladevorgang oder eine falsche manuelle Auswahl kann zur falschen Bindung führen. Die XML wird beim erneuten Speichern derselben Revision aktualisiert.

## Grenzen

- Kein eigener Engine-Slot, kein getrenntes Konto, Waffeninventar, Spawnpunkt, Fahrzeug- oder Missionssystem. Keine Übernahme von Story-Kleidung, keine Hybridkörper und kein vollständiger Online-Editor.
- Der experimentelle Radadapter ist auf Build 3889 beschränkt. Er beobachtet den Modus und neutralisiert die untere Auswahl im laufenden Selektor. Das Originalbild bleibt sichtbar. Die Reihenfolge der Spielskripte kann die Eingabe beeinflussen. Die Mod deaktiviert GTA Online nicht systemweit.
- Keine Schreibzugriffe auf RPF-Dateien oder Speicherordner anderer Mods. Zusammenspiel im Spiel noch ungeprüft.

## Entwicklung

Mit .NET SDK 8 und entpacktem Nightly.219 SDK im Verzeichnis `/path/to/sdk` ausführen.

```sh
dotnet run --project tests -c Release
dotnet build src/SlotFour.csproj -c Release -p:GameReferences=/path/to/sdk
```

Die Tests prüfen den XML-Speicher, die Bindung an synthetische Spielstände und die Radlogik ohne GTA. Die CI baut die x64-DLL mit der geprüften SDK-Version. Keine Rockstar-Dateien oder externen Laufzeitbibliotheken im Paket.
