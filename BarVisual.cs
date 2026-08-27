using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;
using System.Windows.Media.Effects;
// WPF und WinForms bringen beide Color/Rectangle/Brushes mit -- hier gilt WPF.
using Color = System.Windows.Media.Color;
using Rectangle = System.Windows.Shapes.Rectangle;
using FontFamily = System.Windows.Media.FontFamily;
using Panel = System.Windows.Controls.Panel;

namespace Windows11SoundbarChanger;

/// <summary>
/// Die Leiste als Baustein: Rahmen, Beschriftung, Balken, Sterne,
/// Rasterzeilen -- alles aus einem Theme aufgebaut. Sie steckt sowohl im
/// Anzeigefenster als auch als Vorschau im Theme-Auswahlfenster, damit
/// beide garantiert gleich aussehen.
/// </summary>
internal sealed class BarVisual : Border
{
    private readonly Theme _theme;
    private readonly Lang _lang;

    private TextBlock _title = null!;
    private TextBlock _value = null!;
    private UniformGrid? _blocks;
    private Border? _groove;
    private Rectangle? _grooveFill;
    private Rectangle? _grooveKnob;

    private double _level;
    private bool _muted;

    public BarVisual(Theme theme, Lang lang)
    {
        _theme = theme;
        _lang = lang;
        Build();
        // Runde Ecken: der Rahmen wird zwar rund gezeichnet, die Flaeche
        // dahinter aber eckig -- an den Ecken guckten dunkle Zipfel heraus.
        // Deshalb die ganze Leiste auf dieselbe abgerundete Form beschneiden.
        SizeChanged += (_, _) => UpdateClip();
    }

    private void UpdateClip()
    {
        double r = _theme.CornerRadius;
        if (r <= 0 || ActualWidth <= 0 || ActualHeight <= 0)
        {
            Clip = null;
            return;
        }
        Clip = new RectangleGeometry(new Rect(0, 0, ActualWidth, ActualHeight), r, r);
    }

    private void Build()
    {
        Background = Fade(_theme.Brush(_theme.Background, "#000000"), _theme.BackgroundOpacity);
        BorderBrush = _theme.Brush(_theme.BorderColor, "#00FFFF");
        BorderThickness = new Thickness(_theme.BorderThickness);
        CornerRadius = new CornerRadius(_theme.CornerRadius);
        SnapsToDevicePixels = true;
        UseLayoutRounding = true;

        if (_theme.Glow)
        {
            Effect = new DropShadowEffect
            {
                Color = Theme.ParseColor(_theme.BorderColor, Colors.Cyan),
                BlurRadius = 22,
                ShadowDepth = 0,
                Opacity = 0.85,
            };
        }

        var layers = new Grid();
        if (_theme.Stars) layers.Children.Add(BuildStars());
        layers.Children.Add(BuildContent());
        if (_theme.Scanlines) layers.Children.Add(BuildScanlines());
        Child = layers;
    }

    private UIElement BuildContent()
    {
        var grid = new Grid { Margin = new Thickness(12, 7, 12, 9) };
        grid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        grid.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });

        var font = new FontFamily(_theme.FontFamily + ", Comic Sans MS, Segoe UI");

        _title = new TextBlock
        {
            Text = Caption(_theme.TitleText),
            FontFamily = font,
            FontSize = _theme.FontSize,
            FontWeight = FontWeights.Bold,
            Foreground = _theme.Brush(_theme.TitleColor, "#00FFFF"),
            VerticalAlignment = System.Windows.VerticalAlignment.Center,
        };
        _value = new TextBlock
        {
            Text = "0%",
            FontFamily = font,
            FontSize = _theme.FontSize,
            FontWeight = FontWeights.Bold,
            Foreground = _theme.Brush(_theme.ValueColor, "#FFFF00"),
            HorizontalAlignment = System.Windows.HorizontalAlignment.Right,
            VerticalAlignment = System.Windows.VerticalAlignment.Center,
        };

        var head = new Grid();
        head.Children.Add(_title);
        head.Children.Add(_value);
        Grid.SetRow(head, 0);
        grid.Children.Add(head);

        var barHost = new Grid
        {
            Height = _theme.BarHeight,
            VerticalAlignment = System.Windows.VerticalAlignment.Center,
            Margin = new Thickness(0, 8, 0, 0),
        };
        Grid.SetRow(barHost, 1);
        grid.Children.Add(barHost);

        if (_theme.BarStyle.Equals("groove", StringComparison.OrdinalIgnoreCase)) BuildGroove(barHost);
        else BuildBlocks(barHost);

        return grid;
    }

    /// <summary>Kloetzchen-Balken -- der Equalizer-Look.</summary>
    private void BuildBlocks(Panel host)
    {
        _blocks = new UniformGrid { Rows = 1, Columns = Math.Max(4, _theme.BlockCount) };
        for (int i = 0; i < _blocks.Columns; i++)
        {
            _blocks.Children.Add(new Rectangle
            {
                Margin = new Thickness(1, 0, 1, 0),
                Fill = _theme.Brush(_theme.EmptyColor, "#1A1A1A"),
            });
        }
        host.Children.Add(_blocks);
    }

    /// <summary>Rille mit Schieber -- der Regler von glappa.de.</summary>
    private void BuildGroove(Panel host)
    {
        _grooveFill = new Rectangle
        {
            HorizontalAlignment = System.Windows.HorizontalAlignment.Left,
            Fill = _theme.Brush(_theme.FillColor, "#FF00FF"),
            Width = 0,
        };
        _grooveKnob = new Rectangle
        {
            HorizontalAlignment = System.Windows.HorizontalAlignment.Left,
            Fill = _theme.Brush(_theme.KnobColor, "#FFFFFF"),
            Width = 10,
        };
        if (_theme.Glow)
            _grooveFill.Effect = new DropShadowEffect { Color = Theme.ParseColor(_theme.FillColor, Colors.Magenta), BlurRadius = 14, ShadowDepth = 0 };

        var inner = new Grid { ClipToBounds = true };
        inner.Children.Add(_grooveFill);
        inner.Children.Add(_grooveKnob);

        _groove = new Border
        {
            Background = _theme.Brush(_theme.GrooveColor, "#0A0A0A"),
            BorderBrush = _theme.Brush(_theme.GrooveBorderColor, "#555555"),
            BorderThickness = new Thickness(2),
            Child = inner,
        };
        _groove.SizeChanged += (_, _) => RenderGroove();
        host.Children.Add(_groove);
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
            Canvas.SetLeft(dot, rnd.NextDouble() * (_theme.Width - 8));
            Canvas.SetTop(dot, rnd.NextDouble() * (_theme.Height - 8));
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

    // ── Werte anzeigen ──────────────────────────────────────────────────
    public void SetLevel(double level, bool muted)
    {
        _level = Math.Clamp(level, 0, 1);
        _muted = muted;

        int percent = (int)Math.Round(_level * 100);
        _value.Text = percent + (_theme.ShowPercentSign ? "%" : "");
        _title.Text = Caption(_muted ? _theme.MuteText : _theme.TitleText);

        var muteBrush = _theme.Brush(_theme.MuteColor, "#FF4444");
        _title.Foreground = _muted ? muteBrush : _theme.Brush(_theme.TitleColor, "#00FFFF");
        _value.Foreground = _muted ? muteBrush : _theme.Brush(_theme.ValueColor, "#FFFF00");
        if (_theme.Glow)
        {
            _title.Effect = new DropShadowEffect { Color = ((SolidColorBrush)_title.Foreground).Color, BlurRadius = 12, ShadowDepth = 0 };
            _value.Effect = new DropShadowEffect { Color = ((SolidColorBrush)_value.Foreground).Color, BlurRadius = 12, ShadowDepth = 0 };
        }

        if (_blocks != null) RenderBlocks();
        if (_groove != null) RenderGroove();
    }

    private void RenderBlocks()
    {
        var blocks = _blocks!;
        int n = blocks.Children.Count;
        int lit = (int)Math.Round(_level * n);
        var from = Theme.ParseColor(_theme.FillColor, Colors.Magenta);
        var to = string.IsNullOrWhiteSpace(_theme.FillColorEnd) ? from : Theme.ParseColor(_theme.FillColorEnd, from);
        var empty = _theme.Brush(_theme.EmptyColor, "#1A1A1A");

        for (int i = 0; i < n; i++)
        {
            var rect = (Rectangle)blocks.Children[i];
            if (i < lit)
            {
                double t = n <= 1 ? 0 : (double)i / (n - 1);
                var c = _muted ? Theme.ParseColor(_theme.MuteColor, Colors.Red) : Mix(from, to, t);
                rect.Fill = new SolidColorBrush(c);
                rect.Opacity = _muted ? 0.55 : 1;
                rect.Effect = _theme.Glow ? new DropShadowEffect { Color = c, BlurRadius = 10, ShadowDepth = 0, Opacity = 0.9 } : null;
            }
            else
            {
                rect.Fill = empty;
                rect.Opacity = 1;
                rect.Effect = null;
            }
        }
    }

    private void RenderGroove()
    {
        var groove = _groove!;
        double inner = Math.Max(0, groove.ActualWidth - groove.BorderThickness.Left * 2);
        if (inner <= 0) return;
        double knob = _grooveKnob!.Width;
        double travel = Math.Max(0, inner - knob);
        _grooveFill!.Width = Math.Max(0, travel * _level + knob / 2);
        _grooveKnob.Margin = new Thickness(travel * _level, 0, 0, 0);
        _grooveFill.Fill = _muted ? _theme.Brush(_theme.MuteColor, "#FF4444") : _theme.Brush(_theme.FillColor, "#FF00FF");
    }

    /// <summary>Platzhalter aus der Sprachdatei einsetzen und -- wenn das
    /// Theme es will -- gross schreiben.</summary>
    private string Caption(string text)
    {
        string s = _lang.Words(text);
        return _theme.UppercaseTitle ? s.ToUpperInvariant() : s;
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
}
