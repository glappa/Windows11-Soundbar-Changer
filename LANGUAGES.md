# Sprachen

Sprachen funktionieren genau wie Themes: **eine JSON-Datei** pro Sprache im
Ordner `lang`. Der Dateiname ohne `.json` ist der Name, unter dem die Sprache
ausgewaehlt wird (`en`, `de`, `fr`, ...).

Mitgeliefert sind `en` (Standard) und `de`.

## Eine Sprache hinzufuegen

1. `lang/en.json` kopieren und umbenennen, z.B. `lang/fr.json`
2. `Name` auf den Anzeigenamen setzen (`"Français"`) und die Texte uebersetzen
3. Speichern, **als UTF-8** &mdash; sonst werden Zeichen wie `é` oder `ä` zu Kauderwelsch
4. Im Auswahlfenster oben rechts oder im Menue des Infobereichs auswaehlen

Fehlende Eintraege fallen auf Englisch zurueck. Eine halbfertige Uebersetzung
ist also nutzbar &mdash; man kann Zeile fuer Zeile weitermachen.

## Alle Eintraege

### Auf der Leiste

| Feld | Beispiel (en) | Bedeutung |
|---|---|---|
| `Name` | `English` | Anzeigename in der Auswahl |
| `Volume` | `Volume` | Wird fuer `{volume}` im Theme eingesetzt |
| `Muted` | `Muted` | Wird fuer `{muted}` im Theme eingesetzt |

Ein Theme schreibt also nicht "Volume", sondern `{volume}` &mdash; und bleibt
dadurch in jeder Sprache richtig. Wer den Text fest verdrahten will, schreibt
ihn einfach direkt ins Theme.

### Menue im Infobereich

| Feld | Beispiel (en) |
|---|---|
| `MenuThemes` | `Themes…` |
| `MenuSwitchTheme` | `Switch theme` |
| `MenuNextTheme` | `Next theme ({hotkey})` |
| `MenuLanguage` | `Language` |
| `MenuShowBar` | `Show bar` |
| `MenuOpenThemeFolder` | `Open theme folder` |
| `MenuQuit` | `Quit` |

### Auswahlfenster

| Feld | Beispiel (en) |
|---|---|
| `WindowTitle` | `Windows11-Soundbar Changer — Themes` |
| `WindowHint` | `Click a theme — it applies right away and is remembered.` |
| `WindowActive` | `active` |
| `WindowFile` | `File` |
| `WindowLanguage` | `Language` |
| `WindowOpenFolder` | `Open theme folder` |
| `WindowReload` | `Reload` |
| `WindowClose` | `Close` |
| `WindowNoThemes` | `No themes found. …` |
| `WindowHotkeyHint` | `{hotkey} switches to the next theme` |
| `WindowSettings` | `Settings` |
| `WindowDuplicate` | `Copy & edit` |
| `SettingAutostart` | `Start with Windows` |
| `SettingHook` | `Replace the Windows volume bar` |
| `SettingExternal` | `Also show for other programs` |
| `SettingScreen` | `Show on` |
| `ScreenPrimary` | `main screen` |
| `ScreenMouse` | `screen with the mouse` |

### Meldungen

| Feld | Platzhalter |
|---|---|
| `HookWarning` | `{error}` &mdash; erscheint, wenn die Lautstaerketasten nicht abgefangen werden konnten |
| `ThemeError` | `{theme}`, `{error}` &mdash; erscheint bei einer kaputten Theme-Datei |

## Platzhalter

| Platzhalter | Wo | Wird ersetzt durch |
|---|---|---|
| `{volume}` | Theme (`TitleText`) | `Volume` aus der Sprachdatei |
| `{muted}` | Theme (`MuteText`) | `Muted` aus der Sprachdatei |
| `{hotkey}` | `MenuNextTheme`, `WindowHotkeyHint` | Das eingestellte Kuerzel, z.B. `Ctrl+Alt+B` |
| `{error}` | `HookWarning`, `ThemeError` | Die Fehlermeldung von Windows |
| `{theme}` | `ThemeError` | Name des Themes |

Zeilenumbrueche schreibt man in JSON als `\n`.

## Beispiel

`lang/fr.json`:

```json
{
  "Name": "Français",
  "Volume": "Volume",
  "Muted": "Muet",
  "MenuThemes": "Thèmes…",
  "MenuSwitchTheme": "Changer de thème",
  "MenuNextTheme": "Thème suivant ({hotkey})",
  "MenuLanguage": "Langue",
  "MenuShowBar": "Afficher la barre",
  "MenuOpenThemeFolder": "Ouvrir le dossier des thèmes",
  "MenuQuit": "Quitter"
}
```

Der Rest bleibt englisch, bis er ebenfalls uebersetzt ist.
