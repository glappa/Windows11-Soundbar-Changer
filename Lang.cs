using System.IO;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Windows11SoundbarChanger;

/// <summary>
/// Eine Sprache ist -- genau wie ein Theme -- eine JSON-Datei, hier im
/// Ordner "lang". Wer uebersetzen will, kopiert en.json, benennt sie um
/// (z.B. fr.json), aendert die Texte und waehlt sie im Programm aus.
/// Fehlende Eintraege fallen auf Englisch zurueck, eine halbfertige
/// Uebersetzung ist also nie ein Problem.
/// </summary>
public sealed class Lang
{
    /// <summary>Anzeigename in der Auswahl, z.B. "Deutsch".</summary>
    public string Name { get; set; } = "";

    // --- Texte auf der Leiste ---
    public string Volume { get; set; } = "Volume";
    public string Muted { get; set; } = "Muted";

    // --- Menue im Infobereich ---
    public string MenuThemes { get; set; } = "Themes…";
    public string MenuSwitchTheme { get; set; } = "Switch theme";
    public string MenuNextTheme { get; set; } = "Next theme ({hotkey})";
    public string MenuLanguage { get; set; } = "Language";
    public string MenuShowBar { get; set; } = "Show bar";
    public string MenuOpenThemeFolder { get; set; } = "Open theme folder";
    public string MenuQuit { get; set; } = "Quit";

    // --- Auswahlfenster ---
    public string WindowTitle { get; set; } = "Windows11-Soundbar Changer — Themes";
    public string WindowHint { get; set; } = "Click a theme — it applies right away and is remembered.";
    public string WindowActive { get; set; } = "active";
    public string WindowFile { get; set; } = "File";
    public string WindowLanguage { get; set; } = "Language";
    public string WindowOpenFolder { get; set; } = "Open theme folder";
    public string WindowReload { get; set; } = "Reload";
    public string WindowClose { get; set; } = "Close";
    public string WindowNoThemes { get; set; } = "No themes found. Use \"Open theme folder\" and drop a .json file in there.";
    public string WindowHotkeyHint { get; set; } = "{hotkey} switches to the next theme";
    public string WindowSettings { get; set; } = "Settings";
    public string WindowDuplicate { get; set; } = "Copy & edit";
    public string SettingAutostart { get; set; } = "Start with Windows";
    public string SettingHook { get; set; } = "Replace the Windows volume bar";
    public string SettingExternal { get; set; } = "Also show for other programs";
    public string SettingScreen { get; set; } = "Show on";
    public string ScreenPrimary { get; set; } = "main screen";
    public string ScreenMouse { get; set; } = "screen with the mouse";

    // --- Meldungen ---
    public string HookWarning { get; set; } = "The volume keys could not be intercepted:\n{error}\n\nThe bar still works, but Windows shows its own one next to it.";
    public string ThemeError { get; set; } = "Theme \"{theme}\" could not be read:\n{error}";

    [JsonIgnore] public string Id { get; set; } = "";
    [JsonIgnore] public string DisplayName => string.IsNullOrWhiteSpace(Name) ? Id : Name;

    private static readonly JsonSerializerOptions Options = new()
    {
        PropertyNameCaseInsensitive = true,
        ReadCommentHandling = JsonCommentHandling.Skip,
        AllowTrailingCommas = true,
        WriteIndented = true,
    };

    public static Lang Load(string path)
    {
        var lang = JsonSerializer.Deserialize<Lang>(File.ReadAllText(path), Options) ?? new Lang();
        lang.Id = Path.GetFileNameWithoutExtension(path);
        return lang;
    }

    public static List<Lang> LoadAll(string directory)
    {
        var list = new List<Lang>();
        if (!Directory.Exists(directory)) return list;
        foreach (string file in Directory.GetFiles(directory, "*.json").OrderBy(f => f))
        {
            try { list.Add(Load(file)); }
            catch (Exception) { /* unlesbar -- ueberspringen */ }
        }
        return list;
    }

    /// <summary>Platzhalter ersetzen: Fill("Next theme ({hotkey})", "hotkey", "Ctrl+Alt+B").</summary>
    public static string Fill(string text, params string[] pairs)
    {
        for (int i = 0; i + 1 < pairs.Length; i += 2)
            text = text.Replace("{" + pairs[i] + "}", pairs[i + 1]);
        return text;
    }

    /// <summary>Setzt {volume} und {muted} in einem Theme-Text ein.</summary>
    public string Words(string text) => Fill(text ?? "", "volume", Volume, "muted", Muted);
}
