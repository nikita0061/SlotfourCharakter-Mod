# SlotFour · 0.7.1 Preview

Experimenteller vierter Charakter im Story-Modus von GTA V Legacy 1.0.3889.0 für Windows x64. Der Code erstellt einen separaten männlichen Freemode-Ped und übergibt die Steuerung mit CHANGE_PLAYER_PED. Beim Rückwechsel sucht er die ursprüngliche Figur über Handle und Modell. Der interne Story-Index bleibt der von GTA. Die Engine kann die ursprüngliche Figur entfernen oder weiter auf deren Daten zugreifen.

**Die Preview ist noch nicht im Spiel getestet.** Nur mit gesicherten Testspielständen offline ausprobieren. Vorab Autospeichern abschalten. Während SlotFour aktiv ist in der Nähe bleiben, keine Mission starten, den Spielstand nicht laden oder in GTA speichern. Keine Skripte neu laden. Falls die Story-Figur fehlt oder der Wechsel hängen bleibt, ohne Speichern beenden und den Testspielstand ohne die Mod laden.

## Update von 0.3.x bis 0.7.0

Spiel schließen und nur `scripts/SlotFour.dll` ersetzen. INI und Profilordner behalten. Die bestehenden Profile bleiben lesbar. Neue Gesichtsmerkmale starten bei alten Profilen mit dem neutralen Wert 0. Die optionale Handy-Anbindung benötigt eine kompatible iFruitAddon2.dll im scripts-Ordner, beispielsweise aus der verwendeten Jailbreak-Installation. Keine zweite Kopie installieren.

## Einstellungen im Spiel

Im freien Spiel zu Fuß **SlotFour** im Handy anrufen oder **Strg+O** drücken. Mit der vierten Figur lässt sich bei geöffnetem eigenem Rad auch **Y** (Standardbelegung zum Einsteigen) verwenden. Der Anruf ist optional. Wenn das Handy beim Freemode-Modell nicht verfügbar ist, kann der Kontakt auch von einer Story-Figur aus angerufen werden.

- Mit Steuerkreuz oder Pfeiltasten wählen. A oder Enter öffnet die Namenseingabe oder ändert die Einstellung. B oder Rücktaste schließt das Menü.
- Der Anzeigename unterstützt bis zu 16 Zeichen. Er erscheint im Rad. SlotFour bereitet für das Pausenmenü eine Namenszeile als `scripts/SlotFour/PauseName.png` vor und fordert die Einblendung schon beim Tastendruck an. Das ist experimentell. Bei längeren Pausen kann die Anzeige nach zwei Minuten verschwinden. Bei falscher Position oder Anzeige über anderen Menüseiten die Pausenanzeige ausschalten. Im Log stehen `pause label ready`, `draw` und `clear` für die einzelnen Schritte. Der interne Story-Name bleibt unverändert.
- Pausenanzeige, Rad, automatisches Abnehmen der Maske und Startzoom werden zusammen mit dem Namen in SlotFour.ini gespeichert. Diese Optionen gelten für alle Spielstände. Die Gesichtswerte bleiben in der jeweiligen Spielstand-XML.
- Wenn das Rad abgeschaltet ist, übernimmt GTA sein originales Rad einschließlich Online-Feld. Dann nur Strg+K für SlotFour verwenden.

## Installation

1. Die alte SlotVier.asi aus dem Spielordner entfernen. Das alte INI-Gesicht wird nicht importiert.
2. [Script Hook V](https://www.dev-c.com/gtav/scripthookv/) mit ASI-Loader und [ScriptHookVDotNet v3.7.0-nightly.219](https://github.com/scripthookvdotnet/scripthookvdotnet-nightly/releases/tag/v3.7.0-nightly.219) gemäß Herstelleranleitung installieren. .NET Framework 4.8 erforderlich.
3. Den Ordner `scripts` aus dem Release-ZIP ins Spielverzeichnis kopieren. Für den ersten Test andere Charakterwechsler entfernen. Keine Abhängigkeit von anderen Gameplay-Mods.
4. Für die automatische Zuordnung GTA5Looting mit StorySaveStatus v1 (ab RC57) aktivieren. Beide Skripte müssen im gleichen `scripts`-Ordner liegen. Die mitgelieferte INI verwendet `Provider=Looting`. Auch ohne diesen Schlüssel gilt der Automatikmodus. Wer noch RC56 oder keine kompatible Version hat, kann unter `[Save]` ausdrücklich `Provider=Manual` wählen. Dann öffnet Strg+J die bisherige manuelle Slotliste. Nur bei manueller Auswahl und mehreren Profilordnern ist `Directory=` mit vollständigem Profilpfad erforderlich.
5. Zur Deinstallation Spiel schließen, SlotFour.dll und SlotFour.ini entfernen. Den Profilordner separat sichern.

## Erster Test

- Mit einer Story-Figur zu Fuß auf einer freien Fläche starten. Etwa zwei Meter rechts neben der Figur freihalten.
- **Strg+J** zeigt im Automatikmodus den Status. Sobald GTA5Looting den Spielstand bestätigt, ist keine Auswahl nötig. Das erste Umschalten öffnet die zugehörige XML oder legt sie neu an. Bei mehrdeutiger Zuordnung zuerst in GTA5Looting klären, welcher Spielstand aktiv ist.
- **Strg+K** wechselt zur vierten Figur. Sofort mit **Strg+K** zurückwechseln. Figur, Kleidung, Gesundheit, Waffen und Geld kontrollieren. Für alle drei Story-Figuren wiederholen. Schlägt die Rückkehr fehl, Test abbrechen.
- **Story-Figur → SlotFour** Die Taste für das Charakterrad halten (Standard am Controller Steuerkreuz unten), rechten Stick nach unten bewegen, dann die Taste loslassen. Falls der Online-Dialog erscheint, abbrechen und `Wheel=false` setzen. Das schaltet beide Radfunktionen der Mod ab. Strg+K und Strg+L bleiben verfügbar.
- **SlotFour → Story-Figur** Steuerkreuz unten eine Sekunde halten. Kurzes Antippen löst keine Radaktion aus. Bei geöffnetem Rad den rechten Stick zur Ausgangsfigur bewegen und die Taste loslassen. Michael ist links, Franklin oben, Trevor rechts. Unten funktioniert weiterhin als Rückweg. Die beiden übrigen Story-Figuren bleiben gesperrt. Ohne Auswahl loslassen bricht ab.
- **Haltezeit und Radansicht** Unter Strg+O sind 250 bis 2500 ms in Schritten von 250 ms einstellbar. In der INI unter `[Input]` gelten `WheelHoldMs=1000` und `GameWheel=true` als Standard. Die Ansicht GTA nutzt das im Spiel vorhandene PLAYER_SWITCH. Bei Ladeproblemen oder mit `GameWheel=false` erscheint das klassische SlotFour-Menü. Bei leerem oder fehlerhaftem Rad per Strg+O auf Klassisch umstellen.
- **Zusatzaktionen** Bei geöffnetem Rad A für Gesicht, X für Maske ab, Y für Einstellungen. In der klassischen Ansicht zusätzlich Stick nach oben für Gesicht, links für Maske ab, rechts für Abbruch, unten für Rückkehr. Strg+K bleibt unabhängig von der Haltezeit verfügbar.
- **Gesicht** Direkt per Strg+L oder die letzte Zeile der Einstellungen bei aktiver vierter Figur wählen.

## Gesichtseditor

Drei Seiten zeigen insgesamt 25 Werte. Profil enthält Eltern, Mischwerte, Frisur und die bisherigen fünf Gesichtsregler. Nase & Brauen und Konturen enthalten 15 weitere Regler. Die Kamera übernimmt nur bei aktiver normaler Spielkamera.

| Funktion | Controller | Tastatur |
|---|---|---|
| Seite | LB / RB | Bild hoch / runter |
| Merkmal oder Wert | Steuerkreuz hoch/runter oder links/rechts | Pfeiltasten |
| Drehen und zoomen | Rechter Stick | Q/E und R/F |
| Speichern | A | Enter |
| Schließen | B | Rücktaste oder Strg+L |

Schließen lässt Änderungen am Ped bestehen. Der reguläre Rückwechsel speichert sie ebenfalls. Bei „Nur Vorschau“ erst die Zuordnung mit Strg+J prüfen. Zum Test eine Änderung auf jeder Seite speichern und nach dem Wiedereinstieg kontrollieren.

## Figuren in der Welt

Nach einem Wechsel geht die zurückgelassene Figur im Umkreis von etwa 45 Metern spazieren. Nach einer normalen Rückkehr kann dieselbe vierte Figur beim nächsten Wechsel übernommen werden. Dazu muss sie im gleichen Spielstand, zu Fuß, am Leben und höchstens 175 Meter entfernt sein. Bei größerer Entfernung, Wechsel des Speicherstands oder Entladen der Figur kann GTA den Ped freigeben. Die Mod simuliert keine Tagesabläufe im Hintergrund.

## Masken

**Strg+M** oder bei geöffnetem Rad **X** setzt die Maskenkomponente auf den leeren Freemode-Wert zurück. Nur die vierte Figur ist betroffen. SlotFour schreibt keine Inventardaten. GTA5Looting führt ausgerüstete Masken weiterhin in der Sammlung. Es gibt keine zusätzliche Rückbuchung beim Abnehmen. SlotFour ignoriert Masken aus älteren XML-Outfits und speichert sie künftig nicht als Grundkleidung. Standardmäßig wird nach erkanntem Respawn eine sichtbare Maske einmal nach einer Sekunde abgenommen. Diese Option lässt sich über die Einstellungen deaktivieren. Andere Mods können sie anschließend wieder anlegen. Das Protokoll erfasst Modell- und Texturindex sowie die Rückmeldung nach dem Abnehmen.

## Festnahme und schwarzer Bildschirm

Bei einer Festnahme im vierten Slot prüft die Mod bereits während der Schwarzblende, ob ein neuer, lebender Freemode-Ped zu Fuß ohne Fahndung bereitsteht. Sind die Kollisionen geladen, keine Mission, Zwischensequenz oder Ladephase aktiv und bleibt das Bild 15 Sekunden Spielzeit vollständig schwarz, fordert SlotFour bei aktiver Spielersteuerung einmal das Einblenden an. Bei gesperrter Steuerung lässt sich dieser Versuch unter denselben übrigen Bedingungen mit **Strg+K** anfordern. Die Eingabe wechselt bei schwarzem Bild keine Figur. Die Mod erzwingt keine Spielersteuerung.

Im Log zeigt `arrest fade` die geprüften Bedingungen an. Auf `arrest fade request` sollte `phase gameplay` folgen. Bleibt das Bild schwarz, ohne Speichern beenden. Bei sichtbarem Bild und normaler Steuerung mit Strg+K zur Story-Figur zurückkehren.

## Tod und Rückkehr

Stirbt die zurückgelassene Story-Figur, fordert SlotFour für deren vorhandenen Ped den Rettungsdienst an. Nach 20 Sekunden versucht das Skript bei Bedarf eine Wiederbelebung auf sicherem Boden in der Nähe. Bis zu zwei weitere Versuche folgen im Abstand von fünf Sekunden. Ob der Rettungswagen eintrifft, entscheidet GTA. Es gibt keinen simulierten Krankentransport. Wenn der Ped verschwunden ist oder kein sicherer Boden gefunden wird, den Testspielstand ohne Speichern neu laden.


Bei Tod, einem neuen Ped oder einem unerwarteten Modellwechsel hält SlotFour die ID der Ausgangsfigur fest. Während der Wiederbelebung kann die Story-Figur kurz erscheinen. Bleibt sie 15 Sekunden im freien Spiel aktiv, endet die Wiederherstellung. Bei wieder aktivem Freemode-Ped sind die Rückkehr und das Ablegen der Maske möglich. Nach der Blende zu Fuß ohne Fahndung unten im Menü oder Strg+K wählen. SlotFour schreibt den wiederbelebten Ped nicht in die XML und löscht ihn nicht. Erst ein neuer Wechsel von der Story-Figur aus lädt das gespeicherte Aussehen.

Die Rückkehr setzt voraus, dass GTA die Ausgangsfigur noch mit passender ID und Modell vorhält. Fehlt sie, ohne Speichern neu laden. SlotFour ersetzt in diesem Fall kein Story-Modell. Das Pausenmenü kann weiter den Namen der Story-Figur zeigen.

## Testprotokoll

`scripts/SlotFour/SlotFour.log` wird ab Skriptstart fortgeschrieben. UTC-Zeit, Sitzungskennung und laufende Nummer kennzeichnen jeden Eintrag. Das Log enthält unter anderem Version, Spielzustände, Mod-Eingaben, Wechselentscheidungen, Modell- und Ped-IDs, Editorwerte, Speicherstatus, XML-Schreibvorgänge, Tod, Rückkehr und Fehler. Identische Zustände werden zusammengefasst. Alle 15 Sekunden Spielzeit folgt ein Status. Bei einer Dateisperre werden bis zu 128 Ereignisse zurückgehalten. Bei dauerhafter Sperre oder Spielabbruch können Einträge fehlen.

Für einen Test den Wechsel in beide Richtungen prüfen, Figuren beim Gehen beobachten, zwei Masken wechseln und ablegen, das Pausenmenü öffnen und die Anzeige prüfen. Den Respawn zuletzt mit einem separaten Testspielstand überprüfen. Bei Problemen den Abschnitt ab dem jüngsten START teilen. Ausnahmetexte können lokale Dateipfade enthalten. Wenn START fehlt, zusätzlich ScriptHookVDotNet.log prüfen.

## XML und Spielstände

`scripts/SlotFour/Progress/<32 Hexzeichen>.xml` enthält Gesicht, Frisur, Gesundheit, Rüstung, Komponenten und Prop-Indizes der Freemode-Figur. Der Dateiname verwendet die ersten 128 Bit des SHA-256 über den vollständigen Revisionsschlüssel. Beim Lesen wird der vollständige Schlüssel in der XML geprüft. Die Profilkennung ist der SHA-256 des großgeschriebenen absoluten Profilordners ohne abschließenden Trenner (UTF-8). Nur der manuelle Modus liest SGTA5-Dateien. Änderungen am Spielstand erzeugen einen anderen Schlüssel. XML wird über eine temporäre Datei ersetzt, die Vorgängerversion bleibt als .bak liegen. Bei Fehlern siehe `scripts/SlotFour/SlotFour.log`.

### Automatische Zuordnung

SlotFour liest in stabilen Spielphasen etwa alle 500 ms die Datei `scripts/GTA5Looting.StoryClothingTest.Assets/StorySaveStatus.xml`. Im Automatikmodus liest SlotFour keine SGTA5-Dateien. Es akzeptiert ausschließlich einen bestätigten Status v1 des laufenden GTA-Prozesses. Eine alte Aktualisierungszeit allein macht den Status nicht ungültig. Vor dem Wechsel und dem XML-Schreiben wird erneut geprüft. Bei fehlendem oder offenem Status wartet SlotFour. Wenn die vierte Figur bereits aktiv ist, bleibt der Rückwechsel möglich, bei unklarer Bindung ohne Speicherung.

**Spielstand fortsetzen** — Zuerst zur Story-Figur zurückkehren, dann regulär in GTA speichern. Meldet GTA5Looting in derselben Aktivierung eine neue Revision desselben Profils, übernimmt SlotFour die zuletzt gespeicherte XML, sofern am Ziel noch keine existiert. Das gilt auch beim Speichern in einen anderen Slot. Dafür muss SlotFour die alte und neue Zuordnung in derselben Sitzung beobachten. Eine schon vorhandene XML am Ziel hat Vorrang.

**Spielstand laden** — Eine neue Aktivierung lädt beim Wechsel die genau zugehörige XML. Eine frühere Figur wird nicht auf einen fremden Spielstand kopiert. Das gilt auch beim erneuten Laden derselben Revision. XML-Dateien aus 0.2.0 bleiben für identische Revisionsschlüssel nutzbar. Änderungen am Charakter werden innerhalb derselben Revision aktualisiert, es gibt keine eigene Zeitachse pro Ladevorgang.

**Manueller Modus** — Mit Strg+J die Liste öffnen und mit den Pfeiltasten den tatsächlich geladenen Slot wählen. Enter lädt die XML oder legt eine neue an. Umschalt+Enter kopiert das zuletzt gebundene Profil auf eine freie Revision. Nach einem Ladevorgang erneut zuordnen. Es gibt keinen automatischen Wechsel in diesen Modus.

**Test der Zuordnung** — Strg+J prüfen, ein Gesicht speichern und zur Story-Figur zurückwechseln. In einem zweiten Slot speichern, dessen Bestätigung abwarten und das Gesicht kontrollieren. Danach den ersten Slot wieder laden. Überprüfen, dass nur dessen XML verwendet wird. Bei offenem Status darf keine XML aktualisiert werden.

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

Die Tests prüfen Statusdateien und Aktivierungswechsel, den XML-Speicher, die Bindung an synthetische Spielstände und die Radlogik ohne GTA. Die CI baut die x64-DLL mit der geprüften SDK-Version. Keine Rockstar-Dateien oder externen Laufzeitbibliotheken im Paket.
