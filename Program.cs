using System.IO;
using System.Windows;
using System.Windows.Threading;
using Drawing = System.Drawing;
using Forms = System.Windows.Forms;
using Application = System.Windows.Application;

namespace GlappaVolumeBar;

/// <summary>
/// Startpunkt: haengt sich an die Lautstaerketasten, haelt die Leiste bereit
/// und legt ein Symbol in den Infobereich. Kein Fenster, kein Eintrag in der
/// Taskleiste -- das Ding soll nur auftauchen, wenn die Lautstaerke sich
/// aendert.
/// </summary>
internal static class Program
{
    private static OsdWindow _osd = null!;
    private static Settings _settings = new();
    private static Forms.NotifyIcon? _tray;
    private static double _lastLevel = -1;
    private static bool _lastMute;

    [STAThread]
    public static int Main(string[] args)
    {
        using var mutex = new Mutex(true, "GlappaVolumeBar_SingleInstance", out bool isFirst);
        if (!isFirst) return 0;   // laeuft schon

        string baseDir = AppContext.BaseDirectory;
        _settings = Settings.Load(Path.Combine(baseDir, "settings.json"));

        for (int i = 0; i < args.Length - 1; i++)
            if (args[i] is "--skin" or "-s") _settings.Skin = args[i + 1];

        var app = new Application { ShutdownMode = ShutdownMode.OnExplicitShutdown };
        _osd = new OsdWindow(LoadSkin(_settings.Skin));

        VolumeKeyHook? hook = null;
        if (_settings.HookVolumeKeys)
        {
            try
            {
                hook = new VolumeKeyHook();
                hook.KeyPressed += OnVolumeKey;
            }
            catch (Exception ex)
            {
                Forms.MessageBox.Show(
                    "Die Lautstaerketasten liessen sich nicht abfangen:\n" + ex.Message +
                    "\n\nDie Leiste zeigt trotzdem an, aber Windows blendet seine eigene daneben ein.",
                    "Glappa Volume Bar", Forms.MessageBoxButtons.OK, Forms.MessageBoxIcon.Warning);
            }
        }

        // Aenderungen von aussen (Mixer, Medientasten anderer Programme, Scrollrad
        // auf der Taskleiste) merkt man nur durch Nachsehen.
        var poll = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(Math.Max(80, _settings.PollMs)) };
        poll.Tick += (_, _) => CheckExternalChange();
        poll.Start();

        _tray = BuildTray();

        _lastLevel = SafeLevel();
        _lastMute = SafeMute();
        if (args.Contains("--test")) ShowNow();

        int code = app.Run();

        hook?.Dispose();
        if (_tray != null) { _tray.Visible = false; _tray.Dispose(); }
        return code;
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
        _osd.ShowVolume(_lastLevel, _lastMute);
    }

    private static void CheckExternalChange()
    {
        double level = SafeLevel();
        bool mute = SafeMute();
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

    // ── Skins ───────────────────────────────────────────────────────────
    private static string SkinDir => Path.Combine(AppContext.BaseDirectory, "skins");

    private static Skin LoadSkin(string name)
    {
        try
        {
            string path = Path.Combine(SkinDir, name + ".json");
            if (File.Exists(path)) return Skin.Load(path);
        }
        catch (Exception ex)
        {
            Forms.MessageBox.Show("Skin \"" + name + "\" liess sich nicht lesen:\n" + ex.Message,
                "Glappa Volume Bar", Forms.MessageBoxButtons.OK, Forms.MessageBoxIcon.Warning);
        }
        return new Skin();   // eingebauter Neon-Look
    }

    private static void SwitchSkin(string name)
    {
        _settings.Skin = name;
        _osd.ApplySkin(LoadSkin(name));
        _osd.ShowVolume(SafeLevel(), SafeMute());
        BuildSkinMenu();
    }

    // ── Infobereich ─────────────────────────────────────────────────────
    private static Forms.NotifyIcon BuildTray()
    {
        var icon = new Forms.NotifyIcon
        {
            Icon = BuildIcon(),
            Text = "Glappa Volume Bar",
            Visible = true,
            ContextMenuStrip = new Forms.ContextMenuStrip(),
        };
        icon.DoubleClick += (_, _) => ShowNow();
        _tray = icon;
        BuildSkinMenu();
        return icon;
    }

    private static void BuildSkinMenu()
    {
        var menu = _tray?.ContextMenuStrip;
        if (menu == null) return;
        menu.Items.Clear();

        menu.Items.Add("Leiste zeigen", null, (_, _) => ShowNow());

        var skins = new Forms.ToolStripMenuItem("Skin");
        if (Directory.Exists(SkinDir))
        {
            foreach (string file in Directory.GetFiles(SkinDir, "*.json").OrderBy(f => f))
            {
                string name = Path.GetFileNameWithoutExtension(file);
                var item = new Forms.ToolStripMenuItem(name) { Checked = name == _settings.Skin };
                item.Click += (_, _) => SwitchSkin(name);
                skins.DropDownItems.Add(item);
            }
        }
        if (skins.DropDownItems.Count == 0) skins.Enabled = false;
        menu.Items.Add(skins);

        menu.Items.Add("Skin neu laden", null, (_, _) => SwitchSkin(_settings.Skin));
        menu.Items.Add("Skin-Ordner oeffnen", null, (_, _) =>
        {
            Directory.CreateDirectory(SkinDir);
            System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(SkinDir) { UseShellExecute = true });
        });
        menu.Items.Add(new Forms.ToolStripSeparator());
        menu.Items.Add("Beenden", null, (_, _) => Application.Current.Shutdown());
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
