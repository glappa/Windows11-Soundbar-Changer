using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Effects;
using System.Windows.Shapes;
using System.Windows.Threading;
// WPF und WinForms bringen beide Color/Rectangle mit -- hier gilt WPF.
using Color = System.Windows.Media.Color;
using Rectangle = System.Windows.Shapes.Rectangle;
using Brushes = System.Windows.Media.Brushes;
using FontFamily = System.Windows.Media.FontFamily;

namespace GlappaVolumeBar;

/// <summary>
/// Die Leiste selbst: ein randloses, immer obenauf liegendes Fenster, das
/// nach jeder Aenderung kurz auftaucht und wieder wegblendet. Es nimmt keine
/// Mausklicks an (durchklickbar), damit es niemandem im Weg steht.
/// Der Aufbau steht in C# statt in XAML -- ein Skin soll sich schliesslich
/// zur Laufzeit umbauen lassen.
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

    private Skin _skin;
    private readonly DispatcherTimer _hideTimer = new();

    private TextBlock _title = null!;
    private TextBlock _value = null!;
    private UniformGrid? _blocks;
    private Border? _groove;
    private Rectangle? _grooveFill;
    private Rectangle? _grooveKnob;
    private Grid _barHost = null!;

    private double _level;
    private bool _muted;

    public OsdWindow(Skin skin)
    {
        _skin = skin;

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

        Build();

        _hideTimer.Tick += (_, _) => { _hideTimer.Stop(); FadeOut(); };
        SourceInitialized += (_, _) =>
        {
            var hwnd = new System.Windows.Interop.WindowInteropHelper(this).Handle;
            int ex = GetWindowLong(hwnd, GWL_EXSTYLE);
            SetWindowLong(hwnd, GWL_EXSTYLE, ex | WS_EX_TRANSPARENT | WS_EX_TOOLWINDOW | WS_EX_NOACTIVATE);
        };
    }

    /// <summary>Skin tauschen, ohne das Programm neu zu starten.</summary>
    public void ApplySkin(Skin skin)
    {
        _skin = skin;
        _blocks = null;
        _groove = null;
        Build();
        Render();
    }

    // ── Aufbau ──────────────────────────────────────────────────────────
    private void Build()
    {
        Width = _skin.Width;
        Height = _skin.Height;

        var shell = new Border
        {
            Background = Fade(_skin.Brush(_skin.Background, "#000000"), _skin.BackgroundOpacity),
            BorderBrush = _skin.Brush(_skin.BorderColor, "#00FFFF"),
            BorderThickness = new Thickness(_skin.BorderThickness),
            CornerRadius = new CornerRadius(_skin.CornerRadius),
            SnapsToDevicePixels = true,
        };
        if (_skin.Glow)
        {
            shell.Effect = new DropShadowEffect
            {
                Color = Skin.ParseColor(_skin.BorderColor, Colors.Cyan),
                BlurRadius = 22,
                ShadowDepth = 0,
                Opacity = 0.85,
            };
        }

        var layers = new Grid();
        if (_skin.Stars) layers.Children.Add(BuildStars());
        layers.Children.Add(BuildContent());
        if (_skin.Scanlines) layers.Children.Add(BuildScanlines());
        shell.Child = layers;

        Content = shell;
    }

    private UIElement BuildContent()
    {
        var grid = new Grid { Margin = new Thickness(12, 7, 12, 9) };
        grid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        grid.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });

        var font = new FontFamily(_skin.FontFamily + ", Comic Sans MS, Segoe UI");

        _title = new TextBlock
        {
            Text = _skin.TitleText,
            FontFamily = font,
            FontSize = _skin.FontSize,
            FontWeight = FontWeights.Bold,
            Foreground = _skin.Brush(_skin.TitleColor, "#00FFFF"),
            VerticalAlignment = System.Windows.VerticalAlignment.Center,
        };
        _value = new TextBlock
        {
            Text = "0%",
            FontFamily = font,
            FontSize = _skin.FontSize,
            FontWeight = FontWeights.Bold,
            Foreground = _skin.Brush(_skin.ValueColor, "#FFFF00"),
            HorizontalAlignment = System.Windows.HorizontalAlignment.Right,
            VerticalAlignment = System.Windows.VerticalAlignment.Center,
        };

        var head = new Grid();
        head.Children.Add(_title);
        head.Children.Add(_value);
        Grid.SetRow(head, 0);
        grid.Children.Add(head);

        _barHost = new Grid { Height = _skin.BarHeight, VerticalAlignment = System.Windows.VerticalAlignment.Center, Margin = new Thickness(0, 8, 0, 0) };
        Grid.SetRow(_barHost, 1);
        grid.Children.Add(_barHost);

        if (_skin.BarStyle.Equals("groove", StringComparison.OrdinalIgnoreCase)) BuildGroove();
        else BuildBlocks();

        return grid;
    }

    /// <summary>Kloetzchen-Balken -- der Equalizer-Look.</summary>
    private void BuildBlocks()
    {
        _blocks = new UniformGrid { Rows = 1, Columns = Math.Max(4, _skin.BlockCount) };
        for (int i = 0; i < _blocks.Columns; i++)
        {
            _blocks.Children.Add(new Rectangle
            {
                Margin = new Thickness(1, 0, 1, 0),
                Fill = _skin.Brush(_skin.EmptyColor, "#1A1A1A"),
            });
        }
        _barHost.Children.Add(_blocks);
    }

    /// <summary>Rille mit Schieber -- der Regler von glappa.de.</summary>
    private void BuildGroove()
    {
        _grooveFill = new Rectangle
        {
            HorizontalAlignment = System.Windows.HorizontalAlignment.Left,
            Fill = _skin.Brush(_skin.FillColor, "#FF00FF"),
            Width = 0,
        };
        _grooveKnob = new Rectangle
        {
            HorizontalAlignment = System.Windows.HorizontalAlignment.Left,
            Fill = _skin.Brush(_skin.KnobColor, "#FFFFFF"),
            Width = 10,
        };
        if (_skin.Glow)
            _grooveFill.Effect = new DropShadowEffect { Color = Skin.ParseColor(_skin.FillColor, Colors.Magenta), BlurRadius = 14, ShadowDepth = 0 };

        var inner = new Grid { ClipToBounds = true };
        inner.Children.Add(_grooveFill);
        inner.Children.Add(_grooveKnob);

        _groove = new Border
        {
            Background = _skin.Brush(_skin.GrooveColor, "#0A0A0A"),
            BorderBrush = _skin.Brush(_skin.GrooveBorderColor, "#555555"),
            BorderThickness = new Thickness(2),
            Child = inner,
        };
        _groove.SizeChanged += (_, _) => Render();
        _barHost.Children.Add(_groove);
    }

    /// <summary>Ein paar Sterne wie auf der Seite -- fester Zufallsstartwert,
    /// damit der Himmel bei jedem Start gleich aussieht.</summary>
    private UIElement BuildStars()
    {
        var canvas = new Canvas { IsHitTestVisible = false, ClipToBounds = true };
        var rnd = new Random(1337);
        for (int i = 0; i < 28; i++)
        {
            double size = rnd.NextDouble() < 0.75 ? 1 : 2;
            var dot = new Rectangle
            {
                Width = size,
                Height = size,
                Fill = new SolidColorBrush(Color.FromArgb((byte)rnd.Next(60, 190), 255, 255, 255)),
            };
            Canvas.SetLeft(dot, rnd.NextDouble() * (_skin.Width - 8));
            Canvas.SetTop(dot, rnd.NextDouble() * (_skin.Height - 8));
            canvas.Children.Add(dot);
        }
        return canvas;
    }

    /// <summary>Waagerechte Rasterzeilen -- der Roehrenmonitor-Effekt.</summary>
    private UIElement BuildScanlines()
    {
        var line = new GeometryDrawing(
            new SolidColorBrush(Color.FromArgb(52, 0, 0, 0)),
            null,
            new RectangleGeometry(new Rect(0, 0, 2, 1)));
        var brush = new DrawingBrush(line)
        {
            TileMode = TileMode.Tile,
            Viewport = new Rect(0, 0, 2, 3),
            ViewportUnits = BrushMappingMode.Absolute,
            Stretch = Stretch.None,
        };
        brush.Freeze();
        return new Rectangle { Fill = brush, IsHitTestVisible = false };
    }

    // ── Anzeige ─────────────────────────────────────────────────────────
    public void ShowVolume(double level, bool muted)
    {
        _level = Math.Clamp(level, 0, 1);
        _muted = muted;
        Render();
        Place();

        if (Visibility != Visibility.Visible)
        {
            Visibility = Visibility.Visible;
            Show();
        }
        Topmost = true;
        BeginAnimation(OpacityProperty, new DoubleAnimation(1, TimeSpan.FromMilliseconds(_skin.FadeMs)));

        _hideTimer.Interval = TimeSpan.FromMilliseconds(_skin.VisibleMs);
        _hideTimer.Stop();
        _hideTimer.Start();
    }

    private void FadeOut()
    {
        var anim = new DoubleAnimation(0, TimeSpan.FromMilliseconds(_skin.FadeMs * 2));
        anim.Completed += (_, _) => { if (Opacity <= 0.01) Visibility = Visibility.Hidden; };
        BeginAnimation(OpacityProperty, anim);
    }

    private void Render()
    {
        int percent = (int)Math.Round(_level * 100);
        _value.Text = percent + (_skin.ShowPercentSign ? "%" : "");
        _title.Text = _muted ? _skin.MuteText : _skin.TitleText;

        var muteBrush = _skin.Brush(_skin.MuteColor, "#FF4444");
        _title.Foreground = _muted ? muteBrush : _skin.Brush(_skin.TitleColor, "#00FFFF");
        _value.Foreground = _muted ? muteBrush : _skin.Brush(_skin.ValueColor, "#FFFF00");
        if (_skin.Glow)
        {
            _title.Effect = new DropShadowEffect { Color = ((SolidColorBrush)_title.Foreground).Color, BlurRadius = 12, ShadowDepth = 0 };
            _value.Effect = new DropShadowEffect { Color = ((SolidColorBrush)_value.Foreground).Color, BlurRadius = 12, ShadowDepth = 0 };
        }

        if (_blocks != null) RenderBlocks();
        if (_groove != null) RenderGroove(muteBrush);
    }

    private void RenderBlocks()
    {
        var blocks = _blocks!;
        int n = blocks.Children.Count;
        int lit = (int)Math.Round(_level * n);
        var from = Skin.ParseColor(_skin.FillColor, Colors.Magenta);
        var to = string.IsNullOrWhiteSpace(_skin.FillColorEnd) ? from : Skin.ParseColor(_skin.FillColorEnd, from);
        var empty = _skin.Brush(_skin.EmptyColor, "#1A1A1A");

        for (int i = 0; i < n; i++)
        {
            var rect = (Rectangle)blocks.Children[i];
            if (i < lit)
            {
                double t = n <= 1 ? 0 : (double)i / (n - 1);
                var c = _muted ? Skin.ParseColor(_skin.MuteColor, Colors.Red) : Mix(from, to, t);
                rect.Fill = new SolidColorBrush(c);
                rect.Opacity = _muted ? 0.55 : 1;
                rect.Effect = _skin.Glow ? new DropShadowEffect { Color = c, BlurRadius = 10, ShadowDepth = 0, Opacity = 0.9 } : null;
            }
            else
            {
                rect.Fill = empty;
                rect.Opacity = 1;
                rect.Effect = null;
            }
        }
    }

    private void RenderGroove(SolidColorBrush muteBrush)
    {
        var groove = _groove!;
        double inner = Math.Max(0, groove.ActualWidth - groove.BorderThickness.Left * 2);
        if (inner <= 0) return;
        double knob = _grooveKnob!.Width;
        double travel = Math.Max(0, inner - knob);
        _grooveFill!.Width = Math.Max(0, travel * _level + knob / 2);
        _grooveKnob.Margin = new Thickness(travel * _level, 0, 0, 0);
        _grooveFill.Fill = _muted ? muteBrush : _skin.Brush(_skin.FillColor, "#FF00FF");
    }

    private static Color Mix(Color a, Color b, double t) => Color.FromRgb(
        (byte)(a.R + (b.R - a.R) * t),
        (byte)(a.G + (b.G - a.G) * t),
        (byte)(a.B + (b.B - a.B) * t));

    private static SolidColorBrush Fade(SolidColorBrush brush, double opacity)
    {
        var c = brush.Color;
        var faded = new SolidColorBrush(Color.FromArgb((byte)Math.Clamp(opacity * 255, 0, 255), c.R, c.G, c.B));
        faded.Freeze();
        return faded;
    }

    /// <summary>Setzt das Fenster an die im Skin gewaehlte Ecke des Arbeitsbereichs.</summary>
    private void Place()
    {
        var area = SystemParameters.WorkArea;
        double x, y;

        switch (_skin.Position.ToLowerInvariant())
        {
            case "top-left":     x = area.Left + _skin.OffsetX;                            y = area.Top + _skin.OffsetY; break;
            case "top-right":    x = area.Right - Width - _skin.OffsetX;                   y = area.Top + _skin.OffsetY; break;
            case "top-center":   x = area.Left + (area.Width - Width) / 2 + _skin.OffsetX; y = area.Top + _skin.OffsetY; break;
            case "bottom-left":  x = area.Left + _skin.OffsetX;                            y = area.Bottom - Height - _skin.OffsetY; break;
            case "bottom-right": x = area.Right - Width - _skin.OffsetX;                   y = area.Bottom - Height - _skin.OffsetY; break;
            case "center":       x = area.Left + (area.Width - Width) / 2 + _skin.OffsetX; y = area.Top + (area.Height - Height) / 2 + _skin.OffsetY; break;
            default:             x = area.Left + (area.Width - Width) / 2 + _skin.OffsetX; y = area.Bottom - Height - _skin.OffsetY; break;
        }

        Left = Math.Round(x);
        Top = Math.Round(y);
    }
}
