using System.IO;
using System.Text.Json.Nodes;
using System.Windows;
using Microsoft.Win32;
using System.Windows.Threading;
using Drawing = System.Drawing;
using Forms = System.Windows.Forms;
using Application = System.Windows.Application;

namespace Windows11SoundbarChanger;

/// <summary>
/// Startpunkt: haengt sich an die Lautstaerketasten, haelt die Leiste bereit
/// und legt ein Symbol in den Infobereich. Kein Fenster, kein Eintrag in der
/// Taskleiste -- das Ding soll nur auftauchen, wenn die Lautstaerke sich
/// aendert.
///
/// Theme und Sprache liegen als JSON-Dateien daneben und lassen sich im
/// Auswahlfenster (Doppelklick aufs Symbol), im Menue des Infobereichs oder
/// per Tastenkuerzel wechseln. Beides wird in settings.json gemerkt.
/// </summary>
internal static class Program
{
    private static OsdWindow _osd = null!;
    private static Settings _settings = new();
    private static Lang _lang = new();
    private static Theme _theme = new();
    private static Forms.NotifyIcon? _tray;
    private static ThemeWindow? _picker;
    private static FileSystemWatcher? _themeWatcher;
    private static VolumeKeyHook? _hook;
    private static double _lastLevel = -1;
    private static bool _lastMute;
    private static string? _lastDevice;

    internal static string ThemeDir => Path.Combine(AppContext.BaseDirectory, "themes");
    internal static string LangDir => Path.Combine(AppContext.BaseDirectory, "lang");

    internal static Lang Language => _lang;
    internal static Theme CurrentTheme => _theme;
    internal static string CurrentThemeId => _settings.Theme;
    internal static string CurrentLangId => _settings.Language;
    internal static string CycleHotkey => _settings.CycleThemeHotkey;

    [STAThread]
    public static int Main(string[] args)
    {
        _settings = Settings.Load(Path.Combine(AppContext.BaseDirectory, "settings.json"));
        for (int i = 0; i < args.Length - 1; i++)
        {
            if (args[i] is "--theme" or "-t") _settings.Theme = args[i + 1];
            if (args[i] is "--lang" or "-l") _settings.Language = args[i + 1];
        }

        _lang = LoadLang(_settings.Language);
        _theme = LoadTheme(_settings.Theme);

        // Bild zeichnen und wieder gehen -- vor der Einzelstart-Sperre, damit das
        // auch klappt, waehrend das Programm schon laeuft.
        for (int i = 0; i < args.Length - 1; i++)
        {
            if (args[i] == "--shot")
            {
                _ = new Application();
                SaveWindowImage(args[i + 1]);
                return 0;
            }
            if (args[i] == "--shotbar")
            {
                _ = new Application();
                SaveBarImage(args[i + 1], args.Contains("--muted"));
                return 0;
            }
        }

        using var mutex = new Mutex(true, "Windows11SoundbarChanger_SingleInstance", out bool isFirst);
        if (!isFirst) return 0;   // laeuft schon

        var app = new Application { ShutdownMode = ShutdownMode.OnExplicitShutdown };
        _osd = new OsdWindow(_theme, _lang);

        if (_settings.HookVolumeKeys) SetHook(true);

        // Aenderungen von aussen (Mixer, Medientasten anderer Programme, Scrollrad
        // auf der Taskleiste) merkt man nur durch Nachsehen.
        var poll = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(Math.Max(80, _settings.PollMs)) };
        poll.Tick += (_, _) => CheckExternalChange();
        poll.Start();

        _tray = BuildTray();
        if (_settings.WatchThemeFiles) StartWatcher();

        _lastLevel = SafeLevel();
        _lastMute = SafeMute();
        _lastDevice = CoreAudio.DeviceId;
        if (args.Contains("--test")) ShowNow();
        if (args.Contains("--themes")) OpenPicker();


        int code = app.Run();

        _hook?.Dispose();
        _themeWatcher?.Dispose();
        if (_tray != null) { _tray.Visible = false; _tray.Dispose(); }
        return code;
    }

    // ── Einstellungen zur Laufzeit ──────────────────────────────────────
    internal static bool HookEnabled => _settings.HookVolumeKeys;
    internal static bool ShowOnExternal => _settings.ShowOnExternalChange;
    internal static string ScreenChoice => _settings.Screen;

    /// <summary>Tastenhaken an- oder abschalten, ohne Neustart. Aus heisst:
    /// Windows zeigt wieder seine eigene Leiste.</summary>
    internal static void SetHook(bool on)
    {
        _settings.HookVolumeKeys = on;
        _settings.Save();

        if (!on)
        {
            _hook?.Dispose();
            _hook = null;
            return;
        }
        if (_hook != null) return;

        try
        {
            _hook = new VolumeKeyHook(_settings.CycleThemeHotkey);
            _hook.KeyPressed += OnVolumeKey;
            _hook.CycleTheme += () => _osd.Dispatcher.BeginInvoke(CycleTheme);
        }
        catch (Exception ex)
        {
            _settings.HookVolumeKeys = false;
            _settings.Save();
            Forms.MessageBox.Show(Lang.Fill(_lang.HookWarning, "error", ex.Message),
                "Windows11-Soundbar Changer", Forms.MessageBoxButtons.OK, Forms.MessageBoxIcon.Warning);
        }
    }

    internal static void SetShowOnExternal(bool on)
    {
        _settings.ShowOnExternalChange = on;
        _settings.Save();
    }

    internal static void SetScreen(string choice)
    {
        _settings.Screen = choice;
        _settings.Save();
        _osd.ShowVolume(SafeLevel(), SafeMute());
    }

    // ── Autostart (derselbe Eintrag, den auch der Installer setzt) ──────
    private const string RunKey = @"Software\Microsoft\Windows\CurrentVersion\Run";
    private const string RunName = "Windows11-Soundbar Changer";

    internal static bool AutostartEnabled
    {
        get
        {
            try
            {
                using var key = Registry.CurrentUser.OpenSubKey(RunKey);
                return key?.GetValue(RunName) != null;
            }
            catch (Exception) { return false; }
        }
    }

    internal static void SetAutostart(bool on)
    {
        try
        {
            using var key = Registry.CurrentUser.CreateSubKey(RunKey);
            if (key == null) return;
            if (on) key.SetValue(RunName, "\"" + Environment.ProcessPath + "\"");
            else key.DeleteValue(RunName, false);
        }
        catch (Exception) { /* gesperrte Registry -- dann eben nicht */ }
    }

    // ── Tasten ──────────────────────────────────────────────────────────
    private static void OnVolumeKey(int vk)
    {
        try
        {
            switch (vk)
            {
                case VolumeKeyHook.VK_VOLUME_UP:
                    if (CoreAudio.GetMute()) CoreAudio.SetMute(false);
                    CoreAudio.StepUp();
                    break;
                case VolumeKeyHook.VK_VOLUME_DOWN:
                    if (CoreAudio.GetMute()) CoreAudio.SetMute(false);
                    CoreAudio.StepDown();
                    break;
                case VolumeKeyHook.VK_VOLUME_MUTE:
                    CoreAudio.ToggleMute();
                    break;
            }
        }
        catch (Exception)
        {
            // Geraet gerade gewechselt -- der naechste Tastendruck klappt wieder
        }

        // Der Tastenhaken darf nicht bummeln, sonst wirft Windows ihn raus:
        // Zeichnen deshalb erst nach dem Zurueckkehren.
        _osd.Dispatcher.BeginInvoke(ShowNow);
    }

    private static void ShowNow()
    {
        _lastLevel = SafeLevel();
        _lastMute = SafeMute();
        _lastDevice = CoreAudio.DeviceId;
        _osd.ShowVolume(_lastLevel, _lastMute);
    }

    private static void CheckExternalChange()
    {
        double level = SafeLevel();
        bool mute = SafeMute();

        // Anderes Ausgabegeraet gewaehlt: dessen Pegel ist neu, aber niemand hat
        // die Lautstaerke verstellt -- merken, nicht anzeigen.
        if (CoreAudio.DeviceId != _lastDevice)
        {
            _lastDevice = CoreAudio.DeviceId;
            _lastLevel = level;
            _lastMute = mute;
            return;
        }

        if (Math.Abs(level - _lastLevel) < 0.0005 && mute == _lastMute) return;

        _lastLevel = level;
        _lastMute = mute;
        if (_settings.ShowOnExternalChange) _osd.ShowVolume(level, mute);
    }

    private static double SafeLevel()
    {
        try { return CoreAudio.GetVolume(); } catch { return _lastLevel < 0 ? 0 : _lastLevel; }
    }

    private static bool SafeMute()
    {
        try { return CoreAudio.GetMute(); } catch { return _lastMute; }
    }

    // ── Themes und Sprachen ─────────────────────────────────────────────
    internal static List<Theme> AllThemes() => Theme.LoadAll(ThemeDir);
    internal static List<Lang> AllLangs() => Lang.LoadAll(LangDir);

    private static Theme LoadTheme(string id)
    {
        try
        {
            string path = Path.Combine(ThemeDir, id + ".json");
            if (File.Exists(path)) return Theme.Load(path);
        }
        catch (Exception ex)
        {
            Forms.MessageBox.Show(Lang.Fill(_lang.ThemeError, "theme", id, "error", ex.Message),
                "Windows11-Soundbar Changer", Forms.MessageBoxButtons.OK, Forms.MessageBoxIcon.Warning);
        }
        return new Theme { Id = id };   // eingebauter Neon-Look
    }

    private static Lang LoadLang(string id)
    {
        try
        {
            string path = Path.Combine(LangDir, id + ".json");
            if (File.Exists(path)) return Lang.Load(path);
        }
        catch (Exception) { /* kaputte Datei -- dann eben Englisch */ }
        return new Lang { Id = id };
    }

    /// <summary>Theme setzen, merken, kurz zur Probe zeigen.</summary>
    internal static void ApplyTheme(string id, bool preview = true)
    {
        _settings.Theme = id;
        _settings.Save();
        _theme = LoadTheme(id);
        _osd.ApplyTheme(_theme, _lang);
        if (preview) _osd.ShowVolume(SafeLevel(), SafeMute());
        BuildTrayMenu();
        // Das Auswahlfenster traegt die Farben des Themes -- also komplett neu.
        _picker?.Rebuild();
    }

    /// <summary>Sprache setzen -- danach heisst alles anders, also wird das
    /// Auswahlfenster komplett neu aufgebaut.</summary>
    internal static void ApplyLanguage(string id)
    {
        _settings.Language = id;
        _settings.Save();
        _lang = LoadLang(id);
        _osd.ApplyTheme(_theme, _lang);
        _osd.ShowVolume(SafeLevel(), SafeMute());
        BuildTrayMenu();
        _picker?.Rebuild();
    }

    /// <summary>Naechstes Theme in der Liste -- fuer das Tastenkuerzel.</summary>
    private static void CycleTheme()
    {
        var themes = AllThemes();
        if (themes.Count == 0) return;
        int i = themes.FindIndex(t => t.Id == _settings.Theme);
        ApplyTheme(themes[(i + 1) % themes.Count].Id);
    }

    private static void OpenPicker()
    {
        if (_picker == null)
        {
            _picker = new ThemeWindow();
            _picker.Closed += (_, _) => _picker = null;
            _picker.Show();
        }
        else
        {
            _picker.ReloadList();
            if (_picker.WindowState == WindowState.Minimized) _picker.WindowState = WindowState.Normal;
            _picker.Activate();
        }
    }

    /// <summary>Aktives Theme als neue Datei kopieren, umschalten und im
    /// Editor oeffnen -- der schnellste Weg zu einem eigenen Look.</summary>
    internal static void DuplicateTheme(string id)
    {
        try
        {
            string source = Path.Combine(ThemeDir, id + ".json");
            if (!File.Exists(source)) return;

            string newId = id;
            for (int n = 2; n < 100; n++)
            {
                newId = id + "-" + n;
                if (!File.Exists(Path.Combine(ThemeDir, newId + ".json"))) break;
            }
            string target = Path.Combine(ThemeDir, newId + ".json");

            // Anzeigename mitziehen, sonst heissen zwei Themes gleich
            var node = JsonNode.Parse(File.ReadAllText(source)) as JsonObject ?? new JsonObject();
            string oldName = node["Name"]?.GetValue<string>() ?? id;
            node["Name"] = oldName + " " + newId[(newId.LastIndexOf('-') + 1)..];
            File.WriteAllText(target, node.ToJsonString(new System.Text.Json.JsonSerializerOptions { WriteIndented = true }));

            ApplyTheme(newId);
            System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo("notepad.exe", "\"" + target + "\"") { UseShellExecute = true });
        }
        catch (Exception ex)
        {
            Forms.MessageBox.Show(ex.Message, "Windows11-Soundbar Changer",
                Forms.MessageBoxButtons.OK, Forms.MessageBoxIcon.Warning);
        }
    }

    internal static void OpenThemeFolder()
    {
        Directory.CreateDirectory(ThemeDir);
        System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(ThemeDir) { UseShellExecute = true });
    }

    /// <summary>Wer an einer Theme-Datei bastelt, soll das Ergebnis sofort
    /// sehen -- ohne Klick, ohne Neustart.</summary>
    private static void StartWatcher()
    {
        Directory.CreateDirectory(ThemeDir);
        _themeWatcher = new FileSystemWatcher(ThemeDir, "*.json")
        {
            NotifyFilter = NotifyFilters.LastWrite | NotifyFilters.FileName,
            EnableRaisingEvents = true,
        };

        void Changed(object? s, FileSystemEventArgs e) => _osd.Dispatcher.BeginInvoke(() =>
        {
            // Editoren schreiben oft mehrfach; ein Moment Ruhe reicht als Bremse.
            Thread.Sleep(80);
            if (Path.GetFileNameWithoutExtension(e.Name ?? "") == _settings.Theme)
            {
                _theme = LoadTheme(_settings.Theme);
                _osd.ApplyTheme(_theme, _lang);
                _osd.ShowVolume(SafeLevel(), SafeMute());
                _picker?.Rebuild();
            }
            else _picker?.ReloadList();
            BuildTrayMenu();
        });

        _themeWatcher.Changed += Changed;
        _themeWatcher.Created += Changed;
        _themeWatcher.Deleted += Changed;
        _themeWatcher.Renamed += (s, e) => Changed(s, e);
    }

    /// <summary>Bild des Auswahlfensters in eine PNG-Datei zeichnen, ohne es
    /// zu zeigen. Fuer die Dokumentation gedacht -- und weil ueber einem Spiel
    /// im Vollbild kein Bildschirmfoto vom Fenster moeglich ist.</summary>
    private static void SaveWindowImage(string path)
    {
        var window = new ThemeWindow();
        if (window.Content is not FrameworkElement content) return;
        SavePng(content, window.Width, window.Height, path);
    }

    /// <summary>Dasselbe fuer die Leiste allein -- so entstehen die Bilder in
    /// der Doku, und ein neues Theme laesst sich pruefen, ohne die Tasten zu
    /// druecken. Rundherum bleibt Rand, damit ein Neonschein nicht abgeschnitten
    /// wird.</summary>
    private static void SaveBarImage(string path, bool muted)
    {
        var bar = new BarVisual(_theme, _lang)
        {
            Width = _theme.Width,
            Height = _theme.Height,
            HorizontalAlignment = System.Windows.HorizontalAlignment.Center,
            VerticalAlignment = System.Windows.VerticalAlignment.Center,
        };
        // Die Leiste sitzt mittig in einer groesseren Flaeche -- der freie Rand
        // kommt also aus der Groesse, nicht aus einem Rand am Element selbst
        // (der wuerde beim Zeichnen rechts und unten abgeschnitten).
        var host = new System.Windows.Controls.Grid();
        host.Children.Add(bar);

        double w = _theme.Width + 32, h = _theme.Height + 32;
        host.Measure(new Size(w, h));
        host.Arrange(new Rect(0, 0, w, h));
        host.UpdateLayout();
        // Erst jetzt steht die Breite fest -- Rille und Bloecke rechnen damit.
        bar.SetLevel(0.62, muted);
        host.UpdateLayout();

        SavePng(host, w, h, path);
    }

    private static void SavePng(FrameworkElement content, double width, double height, string path)
    {
        content.Width = width;
        content.Height = height;
        content.Measure(new Size(width, height));
        content.Arrange(new Rect(0, 0, width, height));
        content.UpdateLayout();

        const double scale = 2;   // doppelte Aufloesung, damit Schrift scharf bleibt
        var bmp = new System.Windows.Media.Imaging.RenderTargetBitmap(
            (int)(width * scale), (int)(height * scale),
            96 * scale, 96 * scale, System.Windows.Media.PixelFormats.Pbgra32);
        bmp.Render(content);

        var encoder = new System.Windows.Media.Imaging.PngBitmapEncoder();
        encoder.Frames.Add(System.Windows.Media.Imaging.BitmapFrame.Create(bmp));
        using var file = File.Create(path);
        encoder.Save(file);
    }

    // ── Infobereich ─────────────────────────────────────────────────────
    private static Forms.NotifyIcon BuildTray()
    {
        var icon = new Forms.NotifyIcon
        {
            Icon = BuildIcon(),
            Text = "Windows11-Soundbar Changer",
            Visible = true,
            ContextMenuStrip = new Forms.ContextMenuStrip(),
        };
        icon.DoubleClick += (_, _) => OpenPicker();
        _tray = icon;
        BuildTrayMenu();
        return icon;
    }

    private static void BuildTrayMenu()
    {
        var menu = _tray?.ContextMenuStrip;
        if (menu == null) return;
        menu.Items.Clear();

        menu.Items.Add(_lang.MenuThemes, null, (_, _) => OpenPicker());

        var themes = new Forms.ToolStripMenuItem(_lang.MenuSwitchTheme);
        foreach (var t in AllThemes())
        {
            var item = new Forms.ToolStripMenuItem(t.DisplayName) { Checked = t.Id == _settings.Theme };
            string id = t.Id;
            item.Click += (_, _) => ApplyTheme(id);
            themes.DropDownItems.Add(item);
        }
        if (themes.DropDownItems.Count == 0) themes.Enabled = false;
        menu.Items.Add(themes);

        var langs = new Forms.ToolStripMenuItem(_lang.MenuLanguage);
        foreach (var l in AllLangs())
        {
            var item = new Forms.ToolStripMenuItem(l.DisplayName) { Checked = l.Id == _settings.Language };
            string id = l.Id;
            item.Click += (_, _) => ApplyLanguage(id);
            langs.DropDownItems.Add(item);
        }
        if (langs.DropDownItems.Count == 0) langs.Enabled = false;
        menu.Items.Add(langs);

        if (!string.IsNullOrWhiteSpace(_settings.CycleThemeHotkey))
            menu.Items.Add(Lang.Fill(_lang.MenuNextTheme, "hotkey", _settings.CycleThemeHotkey), null, (_, _) => CycleTheme());

        menu.Items.Add(new Forms.ToolStripSeparator());
        menu.Items.Add(_lang.MenuShowBar, null, (_, _) => ShowNow());
        menu.Items.Add(_lang.MenuOpenThemeFolder, null, (_, _) => OpenThemeFolder());
        menu.Items.Add(new Forms.ToolStripSeparator());
        menu.Items.Add(_lang.MenuQuit, null, (_, _) => Application.Current.Shutdown());
    }

    /// <summary>Symbol fuer den Infobereich: drei Neonbalken, zur Laufzeit
    /// gezeichnet -- so braucht das Projekt keine Bilddateien.</summary>
    private static Drawing.Icon BuildIcon()
    {
        using var bmp = new Drawing.Bitmap(16, 16);
        using (var g = Drawing.Graphics.FromImage(bmp))
        {
            g.Clear(Drawing.Color.Transparent);
            var colors = new[]
            {
                Drawing.Color.FromArgb(0, 255, 255),
                Drawing.Color.FromArgb(255, 0, 255),
                Drawing.Color.FromArgb(255, 255, 0),
            };
            int[] heights = { 6, 11, 8 };
            for (int i = 0; i < 3; i++)
            {
                using var brush = new Drawing.SolidBrush(colors[i]);
                g.FillRectangle(brush, 2 + i * 5, 14 - heights[i], 3, heights[i]);
            }
        }
        return Drawing.Icon.FromHandle(bmp.GetHicon());
    }
}
