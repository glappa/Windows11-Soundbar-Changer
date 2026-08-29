# Windows11-Soundbar Changer

*Replaces the Windows 11 volume flyout with a skinnable one. Themes and
languages are plain JSON files — edit, drop in, click. (Documentation below
is in German; the program itself starts in English.)*

Windows 11 zeigt beim Druck auf die Lautstaerketasten eine graue Leiste, an
der sich **nur die Position** einstellen laesst (Einstellungen &rarr; System
&rarr; Benachrichtigungen &rarr; "Position der Bildschirmanzeigen", ab 24H2;
ohne diesen Schalter ueber den Registry-Wert `PositionIndex`). Groesse,
Farben, Schrift, Anzeigedauer: nicht vorgesehen. Dieses Programm ersetzt sie
durch eine eigene, die komplett aus einer JSON-Datei kommt.

![Glappa Neon](doc/glappa-neon.png)

## Holen und einrichten

**[&rarr; Zu den Downloads](https://github.com/glappa/Windows11-Soundbar-Changer/releases/latest)**

| Datei | Groesse | |
|---|---|---|
| `Windows11-Soundbar-Changer-Setup.exe` | ~2 MB | **Empfohlen.** Doppelklick, Haekchen bei *Mit Windows starten*, Installieren &mdash; fertig. Kein Administrator noetig, alles landet im Benutzerprofil. Fehlt die .NET-Laufzeit, holt der Installer sie selbst. |
| `Windows11-Soundbar-Changer-portable.zip` | ~58 MB | Entpacken und starten. Braucht gar nichts, auch kein .NET. Fuer USB-Stick oder Rechner ohne Installationsrechte. |

Der Installer fragt genau zwei Dinge: Autostart (voreingestellt) und
Desktop-Verknuepfung. Deinstallieren geht ueber *Einstellungen &rarr; Apps*
oder den Eintrag im Startmenue; dabei verschwindet auch der Autostart-Eintrag.


## Themes

| Theme | |
|---|---|
| `glappa-neon` &mdash; Kloetzchen von Magenta nach Cyan, Sterne, Rasterzeilen | ![](doc/glappa-neon.png) |
| `glappa-regler` &mdash; Rille mit weissem Schieber, wie der Player auf glappa.de | ![](doc/glappa-regler.png) |
| `terminal-gruen` &mdash; Roehrenmonitor, Courier, alles gruen | ![](doc/terminal-gruen.png) |
| `vaporwave` &mdash; runde Ecken, Verlauf von Pink nach Violett | ![](doc/vaporwave.png) |
| `bernstein-crt` &mdash; alte Bernsteinroehre mit Schieber | ![](doc/bernstein-crt.png) |
| `win11-schlicht` &mdash; dezent dunkel, nah am Original | ![](doc/win11-schlicht.png) |
| `windows-xp` &mdash; Luna in Blau: Titelleiste mit Verlauf, Lautsprecher, gruene Fortschrittsbloecke | ![](doc/windows-xp.png) |
| `windows-xp-silber` &mdash; dasselbe Fenster in Luna Silber | ![](doc/windows-xp-silber.png) |

Stumm sieht so aus (Farbe und Text kommen aus dem Theme bzw. der Sprache; im
XP-Fenster bekommt der Lautsprecher ein rotes Kreuz):

| Glappa Neon | Windows XP |
|---|---|
| ![Stumm](doc/stumm.png) | ![Stumm in XP](doc/windows-xp-stumm.png) |

## Theme wechseln &mdash; drei Wege

1. **Auswahlfenster:** Doppelklick auf das Symbol im Infobereich. Jedes Theme
   steht dort mit einer echten Vorschau; ein Klick stellt um.
2. **Menue im Infobereich:** Rechtsklick &rarr; *Theme wechseln*.
3. **Tastenkuerzel:** `Ctrl`+`Alt`+`B` schaltet zum naechsten Theme weiter
   (in `settings.json` aenderbar oder mit `""` abschaltbar).

Das Auswahlfenster traegt dabei **die Farben des gerade gewaehlten Themes**
&mdash; Hintergrund, Akzent, Schrift und Leuchten kommen aus derselben Datei
wie die Leiste. Wer umschaltet, sieht das Fenster mitwechseln:

| Glappa Neon | Vaporwave (auf Deutsch) |
|---|---|
| ![Auswahlfenster in Neon](doc/fenster-neon.png) | ![Auswahlfenster in Vaporwave](doc/fenster-vaporwave.png) |

Bringt ein Theme eine eigene Titelleiste mit &mdash; wie die beiden
XP-Themes &mdash;, dann traegt das Fenster sie ebenfalls:

![Auswahlfenster in Windows XP](doc/fenster-xp.png)

Die Wahl wird in `settings.json` gemerkt und gilt nach dem Neustart weiter.
Wer eine Theme-Datei bearbeitet und speichert, sieht die Aenderung **sofort**
&mdash; das Programm schaut dem Ordner zu.

Ausfuehrlich: [THEMES.md](THEMES.md).

## Sprache wechseln

Sprachen funktionieren genau wie Themes: eine JSON-Datei pro Sprache im
Ordner `lang`. Mitgeliefert sind `en` (Standard) und `de`. Umschalten im
Auswahlfenster oben rechts oder im Menue unter *Language / Sprache*.

Die Sprachdatei bestimmt auch die Woerter auf der Leiste: ein Theme schreibt
`{volume}` bzw. `{muted}`, eingesetzt wird, was in der Sprachdatei steht.
Dasselbe Theme auf Deutsch:

![Deutsch](doc/sprache-de.png)

Ausfuehrlich: [LANGUAGES.md](LANGUAGES.md).

## Einstellungen im Fenster

Unter der Theme-Liste sitzt ein kleiner Kasten &mdash; dafuer muss niemand
mehr `settings.json` von Hand aufmachen:

| Schalter | Wirkung |
|---|---|
| **Mit Windows starten** | Legt den Autostart-Eintrag an bzw. entfernt ihn &mdash; denselben, den auch der Installer setzt |
| **Windows-Lautstaerkeleiste ersetzen** | Aus heisst: die Tasten laufen wieder an Windows durch, dessen graue Leiste kommt zurueck |
| **Auch bei anderen Programmen zeigen** | Leiste auch dann, wenn ein anderes Programm die Lautstaerke aendert |
| **Zeigen auf** | Hauptbildschirm oder der Bildschirm, auf dem gerade der Mauszeiger steht |

Der Knopf **Kopieren & aendern** legt das aktive Theme als neue Datei an,
schaltet darauf um und oeffnet sie im Editor. Wer speichert, sieht die
Aenderung sofort auf der Leiste &mdash; der schnellste Weg zu einem eigenen
Look.

## Wie es funktioniert

Die Windows-Leiste erscheint immer dann, wenn die Shell eine Lautstaerketaste
sieht. Das Programm setzt deshalb einen Tastenhaken (`WH_KEYBOARD_LL`) und
**schluckt genau drei Tasten**: Lauter, Leiser, Stumm (dazu, falls
eingestellt, das Theme-Kuerzel). Alle anderen Tasten laufen unveraendert
durch. Die Lautstaerke stellt es danach selbst ueber die Windows-Audiozentrale
(Core Audio / WASAPI) &mdash; in denselben Schritten wie Windows &mdash; und
zeichnet die eigene Leiste.

Aenderungen von aussen (Lautstaerkemischer, Medientasten anderer Programme,
Scrollrad auf der Taskleiste) merkt es durch regelmaessiges Nachsehen und
zeigt die Leiste ebenfalls an.

Das Fenster ist randlos, immer obenauf, taucht in der Taskleiste nicht auf
und ist **durchklickbar** &mdash; es faengt keine Mausklicks ab.

Am System wird nichts veraendert: Ist das Programm nicht gestartet, zeigt
Windows wieder seine eigene Leiste.

## Selbst bauen

Braucht das .NET 8 SDK. Ein Aufruf baut alles, was in ein Release gehoert
&mdash; die kleine EXE, die tragbare Fassung und den Installer:

```powershell
.\build.ps1
```

Ergebnis in `dist\`. Fuer den Installer wird Inno Setup gebraucht
(`winget install JRSoftware.InnoSetup`); fehlt es, entstehen nur die beiden
Programmfassungen.

Zum Entwickeln reicht:

```powershell
dotnet run -c Release
```

Startschalter fuers Ausprobieren:

| Schalter | Wirkung |
|---|---|
| `--theme <name>` | mit diesem Theme starten |
| `--lang <name>` | mit dieser Sprache starten |
| `--test` | Leiste beim Start einmal zeigen |
| `--themes` | Auswahlfenster gleich oeffnen |
| `--shot <datei.png>` | Bild des Auswahlfensters speichern und beenden (fuer die Doku) |
| `--shotbar <datei.png>` | Bild der Leiste allein speichern und beenden; mit `--muted` stumm |

## settings.json

```json
{
  "Theme": "glappa-neon",
  "Language": "en",
  "HookVolumeKeys": true,
  "ShowOnExternalChange": true,
  "PollMs": 250,
  "CycleThemeHotkey": "Ctrl+Alt+B",
  "WatchThemeFiles": true,
  "Screen": "primary"
}
```

| Feld | Bedeutung |
|---|---|
| `Theme` | Dateiname ohne `.json` aus dem Ordner `themes` |
| `Language` | Dateiname ohne `.json` aus dem Ordner `lang` |
| `HookVolumeKeys` | Lautstaerketasten abfangen. `false` laesst Windows' Leiste wieder mitkommen |
| `ShowOnExternalChange` | Auch anzeigen, wenn ein anderes Programm die Lautstaerke aendert |
| `PollMs` | Wie oft dafuer nachgesehen wird (Millisekunden) |
| `CycleThemeHotkey` | Kuerzel zum Weiterschalten, z.B. `"Ctrl+Alt+B"`; `""` schaltet es ab |
| `WatchThemeFiles` | Geaenderte Theme-Dateien sofort uebernehmen |
| `Screen` | `primary` (Hauptbildschirm) oder `mouse` (der mit dem Mauszeiger) |

## Grenzen

* Nur die drei Lautstaerketasten werden abgefangen. Lautstaerkeraeder, die
  direkt am Mixer drehen, loesen Windows' Leiste weiterhin aus &mdash; die
  eigene Anzeige kommt dann zusaetzlich.
* Ueber Spielen im **exklusiven Vollbild** liegt keine fremde Anzeige &mdash;
  auch die von Windows nicht.
* Windows 11 (entwickelt und getestet auf Build 26200), .NET 8.

## Lizenz

MIT &mdash; siehe [LICENSE](LICENSE).
