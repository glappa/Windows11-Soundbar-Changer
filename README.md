# Glappa Volume Bar

Ersetzt die graue Lautstaerkeleiste von Windows 11 durch eine eigene, die
sich per JSON-Datei umskinnen laesst.

![Glappa Neon](doc/glappa-neon.png)

Windows selbst laesst an dieser Anzeige nichts einstellen ausser der
**Position** (Einstellungen &rarr; System &rarr; Benachrichtigungen &rarr;
"Position der Bildschirmanzeigen": unten mittig / oben links / oben mittig,
ab 24H2; ohne diesen Schalter geht es ueber den Registry-Wert
`PositionIndex`). Groesse, Farben, Schrift, Anzeigedauer: nicht vorgesehen.
Deshalb dieses Programm.

## Mitgelieferte Skins

| Skin | |
|---|---|
| `glappa-neon` &mdash; Kloetzchen von Magenta nach Cyan, Sterne, Rasterzeilen | ![](doc/glappa-neon.png) |
| `glappa-regler` &mdash; die Rille mit weissem Schieber vom Player auf glappa.de | ![](doc/glappa-regler.png) |
| `terminal-gruen` &mdash; Roehrenmonitor, Courier, alles gruen | ![](doc/terminal-gruen.png) |
| `win11-schlicht` &mdash; dezent dunkel, falls es doch mal unauffaellig sein soll | ![](doc/win11-schlicht.png) |

Stumm sieht so aus &mdash; Farbe und Text kommen aus `MuteColor` / `MuteText`:

![Stumm](doc/stumm.png)

## Wie es funktioniert

Die Windows-Leiste erscheint immer dann, wenn die Shell eine Lautstaerketaste
sieht. Das Programm setzt deshalb einen Tastenhaken (`WH_KEYBOARD_LL`) und
**schluckt genau drei Tasten**: Lauter, Leiser, Stumm. Alle anderen Tasten
laufen unveraendert durch. Die Lautstaerke stellt es danach selbst ueber die
Windows-Audiozentrale (Core Audio / WASAPI) &mdash; in denselben Schritten,
die Windows benutzt &mdash; und zeichnet die eigene Leiste.

Aenderungen von aussen (Lautstaerkemischer, Medientasten anderer Programme,
Scrollrad auf der Taskleiste) merkt es durch regelmaessiges Nachsehen und
zeigt die Leiste ebenfalls an.

Das Fenster ist randlos, immer obenauf, taucht in der Taskleiste nicht auf
und ist **durchklickbar** &mdash; es faengt keine Mausklicks ab.

## Starten

Fertige EXE bauen (eine Datei, laeuft ohne installiertes .NET):

```powershell
.\publish.ps1
```

Oder direkt aus dem Quelltext (braucht .NET 8 SDK):

```powershell
dotnet run -c Release
```

Automatisch mitstarten: eine Verknuepfung auf die EXE in den Autostart-Ordner
legen &mdash; `Win`+`R`, `shell:startup`, Verknuepfung hineinziehen.

Im Infobereich (unten rechts) sitzt ein kleines Symbol: Skin waehlen, Skin neu
laden, Skin-Ordner oeffnen, beenden. Solange das Programm nicht laeuft, zeigt
Windows wieder seine eigene Leiste &mdash; es wird nichts am System veraendert.

## Eigenen Skin bauen

Eine Datei in `skins/` kopieren, umbenennen, Werte aendern, im Infobereich
"Skin neu laden" klicken. Farben als `#RRGGBB`, Groessen in Bildpunkten.

| Feld | Bedeutung |
|---|---|
| `Background`, `BackgroundOpacity` | Flaeche und Deckkraft (0&ndash;1) |
| `BorderColor`, `BorderThickness`, `CornerRadius` | Rahmen |
| `FontFamily`, `FontSize` | Schrift |
| `TitleText`, `TitleColor` | Beschriftung links |
| `ValueColor`, `ShowPercentSign` | Prozentzahl rechts |
| `BarStyle` | `blocks` (Kloetzchen) oder `groove` (Rille mit Schieber) |
| `BlockCount` | Anzahl Kloetzchen bei `blocks` |
| `FillColor`, `FillColorEnd` | Balkenfarbe; mit zweiter Farbe laeuft sie durch |
| `EmptyColor` | leere Kloetzchen |
| `GrooveColor`, `GrooveBorderColor`, `KnobColor` | Rille und Schieber bei `groove` |
| `BarHeight` | Hoehe des Balkens |
| `MuteColor`, `MuteText` | Aussehen bei stumm |
| `Glow`, `Scanlines`, `Stars` | Neonschein, Rasterzeilen, Sternchen |
| `Width`, `Height` | Fenstergroesse |
| `Position` | `bottom-center`, `bottom-left`, `bottom-right`, `top-center`, `top-left`, `top-right`, `center` |
| `OffsetX`, `OffsetY` | Abstand zur gewaehlten Ecke |
| `VisibleMs`, `FadeMs` | Anzeigedauer und Ein-/Ausblenden |

`settings.json` neben der EXE bestimmt, welcher Skin startet:

```json
{
  "Skin": "glappa-neon",
  "HookVolumeKeys": true,
  "ShowOnExternalChange": true,
  "PollMs": 250
}
```

`HookVolumeKeys: false` laesst die Tasten in Ruhe &mdash; dann zeigt Windows
seine Leiste wieder mit an, und diese hier kommt zusaetzlich.

## Grenzen

* Nur die drei Lautstaerketasten werden abgefangen. Lautstaerkeraeder an
  Tastaturen, die stattdessen direkt am Mixer drehen, loesen die
  Windows-Leiste weiterhin aus &mdash; die eigene Anzeige kommt dann dazu.
* Die Leiste erscheint auf dem Hauptbildschirm.
* Windows 11 (getestet auf Build 26200), .NET 8.

## Lizenz

MIT &mdash; siehe [LICENSE](LICENSE).
