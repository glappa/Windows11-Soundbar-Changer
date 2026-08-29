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
| `CornerRadiusBottom` | `-1` | Rundung der beiden **unteren** Ecken; `-1` heisst "wie oben". Windows XP rundet nur oben |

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
| `BarStyle` | `blocks` | `blocks` = Kloetzchen wie ein Equalizer, `groove` = Rille mit Schieber, `chunks` = Fortschrittsbloecke in einer Rinne wie bei Windows XP |
| `BarHeight` | `18` | Hoehe des Balkens |
| `BlockCount` | `25` | Anzahl der Kloetzchen (nur bei `blocks`) |
| `FillColor` | `#FF00FF` | Farbe des gefuellten Teils |
| `FillColorEnd` | leer | Zweite Farbe. Bei `blocks` laufen die Kloetzchen von links nach rechts durch, bei `chunks` jeder Block von oben nach unten |
| `EmptyColor` | `#1A1A1A` | Farbe der leeren Kloetzchen |
| `GrooveColor` | `#0A0A0A` | Farbe der Rille (bei `groove` und `chunks`) |
| `GrooveBorderColor` | `#555555` | Kante der Rille |
| `KnobColor` | `#FFFFFF` | Farbe des Schiebers |

### Titelleiste (Fensterlook)

Mit `TitleBar` wird aus der Leiste ein kleines Fenster: die Beschriftung
wandert nach oben in eine eigene Leiste, darunter bleiben Balken und
Prozentzahl. So sind die beiden XP-Themes gebaut.

| Feld | Standard | Bedeutung |
|---|---|---|
| `TitleBar` | `false` | Titelleiste an. `TitleText` steht dann dort oben, nicht mehr neben der Zahl |
| `TitleBarColor` | `#0A55D6` | Farbe der Titelleiste |
| `TitleBarColorEnd` | leer | Zweite Farbe: die Leiste laeuft von links nach rechts durch |
| `TitleBarTextColor` | `#FFFFFF` | Farbe der Schrift dort oben (`TitleColor` gilt dann nicht mehr) |
| `TitleBarHeight` | `27` | Hoehe der Titelleiste |
| `TitleBarIcon` | `false` | Lautsprecher links &mdash; bei Stumm mit rotem Kreuz |
| `TitleBarButton` | `false` | Schliessknopf rechts. Reine Zierde: die Anzeige nimmt keine Klicks an |
| `TitleBarButtonColor` | `#E2543C` | Farbe dieses Knopfes |

Ueber die Titelleiste legt sich immer ein Glanz von oben &mdash; hell oben,
ein Hauch Schatten unten. Er passt sich der gewaehlten Farbe an, es gibt also
nichts einzustellen. Das **Auswahlfenster** uebernimmt dieselbe Titelleiste,
sobald ein Theme mit `TitleBar` aktiv ist.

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
* **Ein Fenster statt einer Leiste?** `TitleBar` auf `true`, `BarStyle` auf
  `chunks`, `CornerRadiusBottom` auf `0` &mdash; siehe `windows-xp`. Der
  Rahmen (`BorderColor`) sollte dieselbe Farbe haben wie die Titelleiste,
  sonst wirkt das Fenster wie zusammengeklebt.
* **Nachsehen ohne Tastendruck**: `Windows11SoundbarChanger.exe --theme meins
  --shotbar bild.png` zeichnet die Leiste in eine Datei, `--muted` dazu zeigt
  sie stumm.
* **Position testen**: `OffsetY` ist der Abstand zur Bildschirmkante. Bei
  `bottom-*` also Abstand nach unten.
* Kaputte Dateien werden uebersprungen, nicht angemeckert &mdash; steht ein
  Theme nicht in der Liste, stimmt etwas mit der JSON-Syntax nicht
  (fehlendes Komma, Klammer).
