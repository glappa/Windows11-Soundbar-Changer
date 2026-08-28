using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Threading;
using Forms = System.Windows.Forms;

namespace Windows11SoundbarChanger;

/// <summary>
/// Das Anzeigefenster: randlos, immer obenauf, taucht nach jeder Aenderung
/// kurz auf und blendet wieder weg. Es nimmt keine Mausklicks an
/// (durchklickbar), damit es niemandem im Weg steht. Wie es aussieht,
/// entscheidet allein das Theme in <see cref="BarVisual"/>.
/// </summary>
internal sealed class OsdWindow : Window
{
    private const int GWL_EXSTYLE = -20;
    private const int WS_EX_TRANSPARENT = 0x00000020;
    private const int WS_EX_TOOLWINDOW = 0x00000080;
    private const int WS_EX_NOACTIVATE = 0x08000000;

    [DllImport("user32.dll", EntryPoint = "GetWindowLongW")]
    private static extern int GetWindowLong(IntPtr hWnd, int nIndex);

    [DllImport("user32.dll", EntryPoint = "SetWindowLongW")]
    private static extern int SetWindowLong(IntPtr hWnd, int nIndex, int dwNewLong);

    private readonly DispatcherTimer _hideTimer = new();
    private Theme _theme;
    private Lang _lang;
    private BarVisual _bar;

    public OsdWindow(Theme theme, Lang lang)
    {
        _theme = theme;
        _lang = lang;

        WindowStyle = WindowStyle.None;
        AllowsTransparency = true;
        Background = Brushes.Transparent;
        Topmost = true;
        ShowInTaskbar = false;
        ShowActivated = false;
        ResizeMode = ResizeMode.NoResize;
        Focusable = false;
        Opacity = 0;
        Visibility = Visibility.Hidden;

        _bar = new BarVisual(_theme, _lang);
        Width = _theme.Width;
        Height = _theme.Height;
        Content = _bar;

        _hideTimer.Tick += (_, _) => { _hideTimer.Stop(); FadeOut(); };
        SourceInitialized += (_, _) =>
        {
            var hwnd = new System.Windows.Interop.WindowInteropHelper(this).Handle;
            int ex = GetWindowLong(hwnd, GWL_EXSTYLE);
            SetWindowLong(hwnd, GWL_EXSTYLE, ex | WS_EX_TRANSPARENT | WS_EX_TOOLWINDOW | WS_EX_NOACTIVATE);
        };
    }

    /// <summary>Theme oder Sprache wechseln, ohne das Programm neu zu starten.</summary>
    public void ApplyTheme(Theme theme, Lang lang)
    {
        _theme = theme;
        _lang = lang;
        _bar = new BarVisual(_theme, _lang);
        Width = _theme.Width;
        Height = _theme.Height;
        Content = _bar;
    }

    public void ShowVolume(double level, bool muted)
    {
        _bar.SetLevel(level, muted);
        Place();

        if (Visibility != Visibility.Visible)
        {
            Visibility = Visibility.Visible;
            Show();
        }
        Topmost = true;
        BeginAnimation(OpacityProperty, new DoubleAnimation(1, TimeSpan.FromMilliseconds(_theme.FadeMs)));

        _hideTimer.Interval = TimeSpan.FromMilliseconds(Math.Max(200, _theme.VisibleMs));
        _hideTimer.Stop();
        _hideTimer.Start();
    }

    private void FadeOut()
    {
        var anim = new DoubleAnimation(0, TimeSpan.FromMilliseconds(Math.Max(0, _theme.FadeMs) * 2));
        anim.Completed += (_, _) => { if (Opacity <= 0.01) Visibility = Visibility.Hidden; };
        BeginAnimation(OpacityProperty, anim);
    }

    /// <summary>Arbeitsbereich des Bildschirms, auf dem die Leiste erscheinen
    /// soll -- Hauptbildschirm oder der mit dem Mauszeiger. Windows rechnet in
    /// Geraetepunkten, WPF in eigenen Einheiten; der Faktor dazwischen kommt
    /// vom Fenster selbst, solange es schon einen Bildschirm kennt.</summary>
    private Rect WorkArea()
    {
        if (!Program.ScreenChoice.Equals("mouse", StringComparison.OrdinalIgnoreCase))
            return SystemParameters.WorkArea;

        var screen = Forms.Screen.FromPoint(Forms.Cursor.Position);
        if (screen == null) return SystemParameters.WorkArea;

        double scale = 1;
        var source = System.Windows.PresentationSource.FromVisual(this);
        if (source?.CompositionTarget != null)
        {
            scale = source.CompositionTarget.TransformFromDevice.M11;
        }
        else
        {
            // Noch kein Fenstergriff da: Faktor aus dem Hauptbildschirm ableiten.
            var primary = Forms.Screen.PrimaryScreen;
            if (primary != null && primary.WorkingArea.Width > 0)
                scale = SystemParameters.WorkArea.Width / primary.WorkingArea.Width;
        }

        var w = screen.WorkingArea;
        return new Rect(w.Left * scale, w.Top * scale, w.Width * scale, w.Height * scale);
    }

    /// <summary>Setzt das Fenster an die im Theme gewaehlte Ecke des Arbeitsbereichs.</summary>
    private void Place()
    {
        var area = WorkArea();
        double x, y;

        switch (_theme.Position.ToLowerInvariant())
        {
            case "top-left":     x = area.Left + _theme.OffsetX;                            y = area.Top + _theme.OffsetY; break;
            case "top-right":    x = area.Right - Width - _theme.OffsetX;                   y = area.Top + _theme.OffsetY; break;
            case "top-center":   x = area.Left + (area.Width - Width) / 2 + _theme.OffsetX; y = area.Top + _theme.OffsetY; break;
            case "bottom-left":  x = area.Left + _theme.OffsetX;                            y = area.Bottom - Height - _theme.OffsetY; break;
            case "bottom-right": x = area.Right - Width - _theme.OffsetX;                   y = area.Bottom - Height - _theme.OffsetY; break;
            case "center":       x = area.Left + (area.Width - Width) / 2 + _theme.OffsetX; y = area.Top + (area.Height - Height) / 2 + _theme.OffsetY; break;
            default:             x = area.Left + (area.Width - Width) / 2 + _theme.OffsetX; y = area.Bottom - Height - _theme.OffsetY; break;
        }

        Left = Math.Round(x);
        Top = Math.Round(y);
    }
}
