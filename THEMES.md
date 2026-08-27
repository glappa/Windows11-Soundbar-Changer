# Themes

Ein Theme ist **eine JSON-Datei** im Ordner `themes`. Der Dateiname ohne
`.json` ist der Name, unter dem das Theme ausgewaehlt wird.

Kurz gefasst:

1. Vorhandene Datei kopieren, z.B. `themes/glappa-neon.json` &rarr; `themes/meins.json`
2. Werte aendern und speichern &mdash; **die Leiste uebernimmt es sofort**
3. Im Auswahlfenster (Doppelklick aufs Symbol im Infobereich) anklicken

Alle Felder sind freiwillig. Was fehlt, bleibt auf dem Standardwert; eine
halbfertige Datei ist also kein Problem. Farben schreibt man als `#RRGGBB`
(oder `#AARRGGBB` mit Deckkraft), Groessen in Bildpunkten.

> **Datei als UTF-8 speichern**, wenn Sonderzeichen wie `♪` oder `ä` drin
> stehen. Notepad kann das ("Codierung: UTF-8"), VS Code macht es von selbst.
> Sonst stehen hinterher Zeichen wie `â™ª` auf der Leiste.

## Alle Felder

### Name und Beschreibung

| Feld | Standard | Bedeutung |
|---|---|---|
| `Name` | Dateiname | Anzeigename im Auswahlfenster |
| `Description` | leer | Ein Satz darunter, z.B. woran man das Theme erkennt |

### Rahmen und Flaeche

| Feld | Standard | Bedeutung |
|---|---|---|
| `Background` | `#000000` | Farbe der Flaeche |
| `BackgroundOpacity` | `0.92` | Deckkraft der Flaeche, `0`&ndash;`1` |
| `BorderColor` | `#00FFFF` | Rahmenfarbe |
| `BorderThickness` | `3` | Rahmenstaerke |
| `CornerRadius` | `0` | Eckenrundung. Die Leiste wird auf diese Form beschnitten &mdash; keine Zipfel |

### Schrift

| Feld | Standard | Bedeutung |
|---|---|---|
| `FontFamily` | `Comic Sans MS` | Schriftart; wenn nicht vorhanden, wird der Reihe nach ausgewichen |
| `FontSize` | `15` | Schriftgroesse |
| `TitleText` | `{volume}` | Beschriftung links. `{volume}` wird aus der Sprachdatei gefuellt |
| `TitleColor` | `#00FFFF` | Farbe der Beschriftung |
| `UppercaseTitle` | `false` | Beschriftung in GROSSBUCHSTABEN &mdash; Retro-Look, ohne die Uebersetzung festzunageln |
| `ValueColor` | `#FFFF00` | Farbe der Prozentzahl |
| `ShowPercentSign` | `true` | `85 %` oder nur `85` |

### Balken

| Feld | Standard | Bedeutung |
|---|---|---|
| `BarStyle` | `blocks` | `blocks` = Kloetzchen wie ein Equalizer, `groove` = Rille mit Schieber |
| `BarHeight` | `18` | Hoehe des Balkens |
| `BlockCount` | `25` | Anzahl der Kloetzchen (nur bei `blocks`) |
| `FillColor` | `#FF00FF` | Farbe des gefuellten Teils |
| `FillColorEnd` | leer | Zweite Farbe: die Kloetzchen laufen von `FillColor` nach `FillColorEnd` durch |
| `EmptyColor` | `#1A1A1A` | Farbe der leeren Kloetzchen |
| `GrooveColor` | `#0A0A0A` | Farbe der Rille (nur bei `groove`) |
| `GrooveBorderColor` | `#555555` | Kante der Rille |
| `KnobColor` | `#FFFFFF` | Farbe des Schiebers |

### Stumm

| Feld | Standard | Bedeutung |
|---|---|---|
| `MuteColor` | `#FF4444` | Farbe, wenn der Ton aus ist |
| `MuteText` | `{muted}` | Beschriftung, wenn der Ton aus ist |

### Beiwerk

| Feld | Standard | Bedeutung |
|---|---|---|
| `Glow` | `true` | Neonschein um Rahmen, Schrift und Balken |
| `Scanlines` | `true` | Waagerechte Rasterzeilen wie auf einer Bildroehre |
| `Stars` | `true` | Ein paar Sternchen im Hintergrund |

### Fenster

| Feld | Standard | Bedeutung |
|---|---|---|
| `Width` / `Height` | `340` / `96` | Groesse der Leiste |
| `Position` | `bottom-center` | `bottom-center`, `bottom-left`, `bottom-right`, `top-center`, `top-left`, `top-right`, `center` |
| `OffsetX` / `OffsetY` | `0` / `90` | Abstand zur gewaehlten Ecke |
| `VisibleMs` | `1600` | Wie lange die Leiste stehen bleibt |
| `FadeMs` | `200` | Dauer des Einblendens (Ausblenden dauert doppelt so lang) |

## Beispiel: ein Theme von Grund auf

Ein schmaler blauer Balken oben rechts, der nur kurz aufblitzt:

```json
{
  "Name": "Blauer Streifen",
  "Description": "Schmal, oben rechts, ohne Schnickschnack.",

  "Background": "#0B1220",
  "BackgroundOpacity": 0.9,
  "BorderColor": "#3B82F6",
  "BorderThickness": 1,
  "CornerRadius": 8,

  "FontFamily": "Segoe UI",
  "FontSize": 13,
  "TitleText": "{volume}",
  "TitleColor": "#93C5FD",
  "ValueColor": "#FFFFFF",

  "BarStyle": "groove",
  "FillColor": "#3B82F6",
  "GrooveColor": "#111827",
  "GrooveBorderColor": "#1F2937",
  "KnobColor": "#FFFFFF",
  "BarHeight": 8,

  "MuteColor": "#F87171",
  "MuteText": "{muted}",

  "Glow": false,
  "Scanlines": false,
  "Stars": false,

  "Width": 260,
  "Height": 70,
  "Position": "top-right",
  "OffsetX": 24,
  "OffsetY": 24,
  "VisibleMs": 1200,
  "FadeMs": 120
}
```

Speichern als `themes/blauer-streifen.json` &mdash; fertig, es steht sofort in
der Auswahl.

## Tipps

* **Zum Ausprobieren** die Datei offen lassen: jedes Speichern zeigt die
  Leiste neu, solange das Theme gerade aktiv ist.
* **Kloetzchen oder Rille?** `blocks` wirkt technisch und laut, `groove`
  ruhig. Bei `blocks` bestimmt `BlockCount`, wie fein die Abstufung wirkt.
* **Zwei Farben** (`FillColor` + `FillColorEnd`) geben dem Balken einen
  Verlauf &mdash; sehr wirkungsvoll bei vielen Kloetzchen.
* **Kein Neon?** `Glow`, `Scanlines` und `Stars` auf `false`, `CornerRadius`
  hoch, duenner Rahmen &mdash; siehe `win11-schlicht`.
* **Position testen**: `OffsetY` ist der Abstand zur Bildschirmkante. Bei
  `bottom-*` also Abstand nach unten.
* Kaputte Dateien werden uebersprungen, nicht angemeckert &mdash; steht ein
  Theme nicht in der Liste, stimmt etwas mit der JSON-Syntax nicht
  (fehlendes Komma, Klammer).
