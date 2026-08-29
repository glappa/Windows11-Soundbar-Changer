using System.IO;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Windows.Media;
using Color = System.Windows.Media.Color;
using ColorConverter = System.Windows.Media.ColorConverter;

namespace Windows11SoundbarChanger;

/// <summary>
/// Ein Theme ist eine JSON-Datei im Ordner "themes". Farben als #RRGGBB,
/// Groessen in Bildpunkten. Wer die Leiste umfaerben will, braucht keinen
/// Compiler: Datei speichern -- die Anzeige uebernimmt es sofort.
/// Alle Felder sind freiwillig; was fehlt, bleibt auf dem Standardwert.
/// </summary>
public sealed class Theme
{
    /// <summary>Anzeigename im Auswahlfenster. Leer = Dateiname.</summary>
    public string Name { get; set; } = "";
    /// <summary>Kurzbeschreibung im Auswahlfenster.</summary>
    public string Description { get; set; } = "";

    // --- Rahmen und Flaeche ---
    public string Background { get; set; } = "#000000";
    public double BackgroundOpacity { get; set; } = 0.92;
    public string BorderColor { get; set; } = "#00FFFF";
    public double BorderThickness { get; set; } = 3;
    public double CornerRadius { get; set; } = 0;
    /// <summary>Rundung der beiden unteren Ecken. -1 = wie
    /// <see cref="CornerRadius"/>. Windows XP rundet nur oben.</summary>
    public double CornerRadiusBottom { get; set; } = -1;

    // --- Schrift ---
    public string FontFamily { get; set; } = "Comic Sans MS";
    public double FontSize { get; set; } = 15;
    /// <summary>{volume} und {muted} werden aus der Sprachdatei gefuellt.</summary>
    public string TitleText { get; set; } = "{volume}";
    public string TitleColor { get; set; } = "#00FFFF";
    /// <summary>Beschriftung in Grossbuchstaben zeigen -- so bleibt der
    /// Retro-Look, ohne die Uebersetzung festzunageln.</summary>
    public bool UppercaseTitle { get; set; } = false;
    public string ValueColor { get; set; } = "#FFFF00";
    public bool ShowPercentSign { get; set; } = true;

    // --- Balken ---
    /// <summary>"blocks" = Kloetzchen wie ein alter Equalizer, "groove" = Rille
    /// mit Schieber, "chunks" = Fortschrittsbloecke in einer vertieften Rinne
    /// wie bei Windows XP.</summary>
    public string BarStyle { get; set; } = "blocks";
    public int BlockCount { get; set; } = 25;
    public string FillColor { get; set; } = "#FF00FF";
    /// <summary>Optional: zweite Farbe -- die Kloetzchen laufen dann von FillColor nach FillColorEnd durch.</summary>
    public string FillColorEnd { get; set; } = "";
    public string EmptyColor { get; set; } = "#1A1A1A";
    public string GrooveColor { get; set; } = "#0A0A0A";
    public string GrooveBorderColor { get; set; } = "#555555";
    public string KnobColor { get; set; } = "#FFFFFF";
    public double BarHeight { get; set; } = 18;

    // --- Titelleiste (Fensterlook, z.B. Windows XP) ---
    /// <summary>Kopfzeile im Fensterlook: die Beschriftung wandert aus der
    /// Anzeige hinauf in eine eigene Leiste, darunter bleiben Balken und Zahl.</summary>
    public bool TitleBar { get; set; } = false;
    public string TitleBarColor { get; set; } = "#0A55D6";
    /// <summary>Optional: zweite Farbe -- die Leiste laeuft dann von links
    /// nach rechts durch.</summary>
    public string TitleBarColorEnd { get; set; } = "";
    public string TitleBarTextColor { get; set; } = "#FFFFFF";
    public double TitleBarHeight { get; set; } = 27;
    /// <summary>Lautsprecher links in der Leiste -- mit rotem Kreuz, sobald
    /// der Ton aus ist.</summary>
    public bool TitleBarIcon { get; set; } = false;
    /// <summary>Schliessknopf rechts. Reine Zierde: die Anzeige nimmt keine
    /// Mausklicks an.</summary>
    public bool TitleBarButton { get; set; } = false;
    public string TitleBarButtonColor { get; set; } = "#E2543C";

    // --- Stumm ---
    public string MuteColor { get; set; } = "#FF4444";
    public string MuteText { get; set; } = "{muted}";

    // --- Beiwerk ---
    public bool Glow { get; set; } = true;
    public bool Scanlines { get; set; } = true;
    public bool Stars { get; set; } = true;

    // --- Fenster ---
    public double Width { get; set; } = 340;
    public double Height { get; set; } = 96;
    /// <summary>bottom-center, bottom-left, bottom-right, top-center, top-left, top-right, center</summary>
    public string Position { get; set; } = "bottom-center";
    public double OffsetX { get; set; } = 0;
    public double OffsetY { get; set; } = 90;
    public int VisibleMs { get; set; } = 1600;
    public int FadeMs { get; set; } = 200;

    /// <summary>Untere Rundung, aufgeloest: -1 heisst "wie oben".</summary>
    [JsonIgnore] public double BottomRadius => CornerRadiusBottom < 0 ? CornerRadius : CornerRadiusBottom;

    /// <summary>Dateiname ohne .json -- wird beim Laden gesetzt, steht in keiner Datei.</summary>
    [JsonIgnore] public string Id { get; set; } = "";
    [JsonIgnore] public string DisplayName => string.IsNullOrWhiteSpace(Name) ? Id : Name;

    private static readonly JsonSerializerOptions Options = new()
    {
        PropertyNameCaseInsensitive = true,
        ReadCommentHandling = JsonCommentHandling.Skip,
        AllowTrailingCommas = true,
        WriteIndented = true,
    };

    public static Theme Load(string path)
    {
        var theme = JsonSerializer.Deserialize<Theme>(File.ReadAllText(path), Options) ?? new Theme();
        theme.Id = Path.GetFileNameWithoutExtension(path);
        return theme;
    }

    /// <summary>Alle Themes eines Ordners, alphabetisch. Kaputte Dateien werden
    /// uebersprungen -- eine halbfertige Bastelei soll nicht alles lahmlegen.</summary>
    public static List<Theme> LoadAll(string directory)
    {
        var list = new List<Theme>();
        if (!Directory.Exists(directory)) return list;
        foreach (string file in Directory.GetFiles(directory, "*.json").OrderBy(f => f))
        {
            try { list.Add(Load(file)); }
            catch (Exception) { /* unlesbar -- ueberspringen */ }
        }
        return list;
    }

    public static Color ParseColor(string value, Color fallback)
    {
        try
        {
            if (ColorConverter.ConvertFromString(value) is Color col) return col;
        }
        catch (FormatException) { }
        return fallback;
    }

    public SolidColorBrush Brush(string value, string fallbackHex = "#FFFFFF")
    {
        var b = new SolidColorBrush(ParseColor(value, ParseColor(fallbackHex, Colors.White)));
        b.Freeze();
        return b;
    }
}

/// <summary>Programm-Einstellungen (settings.json neben der EXE).</summary>
public sealed class Settings
{
    /// <summary>Dateiname ohne .json aus dem Ordner "themes".</summary>
    public string Theme { get; set; } = "glappa-neon";
    /// <summary>Dateiname ohne .json aus dem Ordner "lang".</summary>
    public string Language { get; set; } = "en";
    /// <summary>Lautstaerketasten abfangen -- unterdrueckt Windows' eigene Leiste.</summary>
    public bool HookVolumeKeys { get; set; } = true;
    /// <summary>Auch anzeigen, wenn ein anderes Programm die Lautstaerke aendert.</summary>
    public bool ShowOnExternalChange { get; set; } = true;
    public int PollMs { get; set; } = 250;
    /// <summary>Tastenkuerzel zum Weiterschalten der Themes, z.B. "Ctrl+Alt+B".
    /// Leer lassen schaltet die Funktion ab.</summary>
    public string CycleThemeHotkey { get; set; } = "Ctrl+Alt+B";
    /// <summary>Geaenderte Theme-Dateien sofort uebernehmen (praktisch beim Basteln).</summary>
    public bool WatchThemeFiles { get; set; } = true;
    /// <summary>"primary" = immer der Hauptbildschirm, "mouse" = der, auf dem
    /// gerade der Mauszeiger steht.</summary>
    public string Screen { get; set; } = "primary";

    [JsonIgnore] public string Path { get; set; } = "";

    private static readonly JsonSerializerOptions Options = new()
    {
        PropertyNameCaseInsensitive = true,
        ReadCommentHandling = JsonCommentHandling.Skip,
        AllowTrailingCommas = true,
        WriteIndented = true,
    };

    public static Settings Load(string path)
    {
        Settings s;
        try { s = File.Exists(path) ? JsonSerializer.Deserialize<Settings>(File.ReadAllText(path), Options) ?? new Settings() : new Settings(); }
        catch (Exception) { s = new Settings(); }
        s.Path = path;
        return s;
    }

    /// <summary>Merkt die Wahl, damit sie den Neustart ueberlebt.</summary>
    public void Save()
    {
        try
        {
            if (!string.IsNullOrEmpty(Path)) File.WriteAllText(Path, JsonSerializer.Serialize(this, Options));
        }
        catch (Exception) { /* schreibgeschuetzter Ordner -- dann eben nur fuer diese Sitzung */ }
    }
}
