using System.IO;
using System.Text.Json;
using System.Windows.Media;
using Color = System.Windows.Media.Color;
using ColorConverter = System.Windows.Media.ColorConverter;

namespace GlappaVolumeBar;

/// <summary>
/// Ein Skin ist eine JSON-Datei im Ordner "skins". Farben als #RRGGBB,
/// Groessen in Bildpunkten. Wer die Leiste umfaerben will, braucht keinen
/// Compiler -- Datei aendern, im Infobereich "Skin neu laden" klicken.
/// </summary>
public sealed class Skin
{
    public string Name { get; set; } = "Glappa Neon";

    // --- Rahmen und Flaeche ---
    public string Background { get; set; } = "#000000";
    public double BackgroundOpacity { get; set; } = 0.92;
    public string BorderColor { get; set; } = "#00FFFF";
    public double BorderThickness { get; set; } = 3;
    public double CornerRadius { get; set; } = 0;

    // --- Schrift ---
    public string FontFamily { get; set; } = "Comic Sans MS";
    public double FontSize { get; set; } = 15;
    public string TitleText { get; set; } = "♪ LAUTSTAERKE";
    public string TitleColor { get; set; } = "#00FFFF";
    public string ValueColor { get; set; } = "#FFFF00";
    public bool ShowPercentSign { get; set; } = true;

    // --- Balken ---
    /// <summary>"blocks" = Kloetzchen wie ein alter Equalizer, "groove" = Rille mit Schieber.</summary>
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

    // --- Stumm ---
    public string MuteColor { get; set; } = "#FF4444";
    public string MuteText { get; set; } = "STUMM";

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

    public static Skin Load(string path)
    {
        var json = File.ReadAllText(path);
        var opts = new JsonSerializerOptions { PropertyNameCaseInsensitive = true, ReadCommentHandling = JsonCommentHandling.Skip, AllowTrailingCommas = true };
        return JsonSerializer.Deserialize<Skin>(json, opts) ?? new Skin();
    }

    public static Color ParseColor(string value, Color fallback)
    {
        try
        {
            var c = ColorConverter.ConvertFromString(value);
            if (c is Color col) return col;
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
    /// <summary>Dateiname ohne .json aus dem Ordner "skins".</summary>
    public string Skin { get; set; } = "glappa-neon";
    /// <summary>Lautstaerketasten abfangen (und damit Windows' eigene Leiste unterdruecken).</summary>
    public bool HookVolumeKeys { get; set; } = true;
    /// <summary>Auch anzeigen, wenn ein anderes Programm die Lautstaerke aendert.</summary>
    public bool ShowOnExternalChange { get; set; } = true;
    public int PollMs { get; set; } = 250;

    public static Settings Load(string path)
    {
        if (!File.Exists(path)) return new Settings();
        var opts = new JsonSerializerOptions { PropertyNameCaseInsensitive = true, ReadCommentHandling = JsonCommentHandling.Skip, AllowTrailingCommas = true };
        return JsonSerializer.Deserialize<Settings>(File.ReadAllText(path), opts) ?? new Settings();
    }
}
