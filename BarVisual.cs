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
using Path = System.Windows.Shapes.Path;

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
    private UIElement? _waves;
    private UIElement? _muteMark;
    /// <summary>Kloetzchen im XP-Stil: alle gleich gefaerbt, dafuer mit
    /// Verlauf von oben nach unten.</summary>
    private bool _chunks;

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
        double top = _theme.CornerRadius, bottom = _theme.BottomRadius;
        if ((top <= 0 && bottom <= 0) || ActualWidth <= 0 || ActualHeight <= 0)
        {
            Clip = null;
            return;
        }
        Clip = RoundedRect(ActualWidth, ActualHeight, top, bottom);
    }

    /// <summary>Rechteck, das oben und unten verschieden rund sein darf --
    /// Windows XP rundet nur die beiden oberen Ecken.</summary>
    private static Geometry RoundedRect(double w, double h, double top, double bottom)
    {
        double limit = Math.Min(w, h) / 2;
        top = Math.Clamp(top, 0, limit);
        bottom = Math.Clamp(bottom, 0, limit);

        var g = new StreamGeometry();
        using (var c = g.Open())
        {
            c.BeginFigure(new Point(top, 0), true, true);
            c.LineTo(new Point(w - top, 0), true, false);
            c.ArcTo(new Point(w, top), new Size(top, top), 0, false, SweepDirection.Clockwise, true, false);
            c.LineTo(new Point(w, h - bottom), true, false);
            c.ArcTo(new Point(w - bottom, h), new Size(bottom, bottom), 0, false, SweepDirection.Clockwise, true, false);
            c.LineTo(new Point(bottom, h), true, false);
            c.ArcTo(new Point(0, h - bottom), new Size(bottom, bottom), 0, false, SweepDirection.Clockwise, true, false);
            c.LineTo(new Point(0, top), true, false);
            c.ArcTo(new Point(top, 0), new Size(top, top), 0, false, SweepDirection.Clockwise, true, false);
        }
        g.Freeze();
        return g;
    }

    private void Build()
    {
        Background = Fade(_theme.Brush(_theme.Background, "#000000"), _theme.BackgroundOpacity);
        BorderBrush = _theme.Brush(_theme.BorderColor, "#00FFFF");
        BorderThickness = new Thickness(_theme.BorderThickness);
        CornerRadius = new CornerRadius(_theme.CornerRadius, _theme.CornerRadius, _theme.BottomRadius, _theme.BottomRadius);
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
        if (_theme.TitleBar) return BuildWindowLook();

        var grid = new Grid { Margin = new Thickness(12, 7, 12, 9) };
        grid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        grid.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });

        var font = Font();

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

        BuildBar(barHost);

        return grid;
    }

    /// <summary>Die gewuenschte Schrift, mit Ausweichliste dahinter.</summary>
    private FontFamily Font() => new(_theme.FontFamily + ", Comic Sans MS, Segoe UI");

    private void BuildBar(Panel host)
    {
        if (_theme.BarStyle.Equals("groove", StringComparison.OrdinalIgnoreCase)) BuildGroove(host);
        else if (_theme.BarStyle.Equals("chunks", StringComparison.OrdinalIgnoreCase)) BuildChunks(host);
        else BuildBlocks(host);
    }

    // ── Fensterlook (Windows XP) ────────────────────────────────────────
    /// <summary>Statt Beschriftung und Zahl nebeneinander: eine richtige
    /// Titelleiste oben, darunter Balken und Prozentzahl -- so haette
    /// Windows XP eine Lautstaerkeanzeige gebaut.</summary>
    private UIElement BuildWindowLook()
    {
        var grid = new Grid();
        grid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        grid.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });

        var caption = BuildCaption();
        Grid.SetRow(caption, 0);
        grid.Children.Add(caption);

        var body = new Grid { Margin = new Thickness(11, 0, 11, 0) };
        body.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        body.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

        var barHost = new Grid
        {
            Height = _theme.BarHeight,
            VerticalAlignment = System.Windows.VerticalAlignment.Center,
        };
        BuildBar(barHost);
        Grid.SetColumn(barHost, 0);
        body.Children.Add(barHost);

        _value = new TextBlock
        {
            Text = "0%",
            FontFamily = Font(),
            FontSize = _theme.FontSize,
            Foreground = _theme.Brush(_theme.ValueColor, "#000000"),
            MinWidth = 42,
            TextAlignment = TextAlignment.Right,
            Margin = new Thickness(9, 0, 0, 0),
            VerticalAlignment = System.Windows.VerticalAlignment.Center,
        };
        Grid.SetColumn(_value, 1);
        body.Children.Add(_value);

        Grid.SetRow(body, 1);
        grid.Children.Add(body);
        return grid;
    }

    /// <summary>Die Titelleiste: Verlauf von links nach rechts, Glanz von oben,
    /// Lautsprecher links, Schliessknopf rechts.</summary>
    private UIElement BuildCaption()
    {
        double r = Math.Max(0, _theme.CornerRadius - _theme.BorderThickness);

        var content = new Grid { Margin = new Thickness(6, 0, 3, 0) };
        content.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        content.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        content.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

        if (_theme.TitleBarIcon)
        {
            var speaker = BuildSpeaker();
            Grid.SetColumn(speaker, 0);
            content.Children.Add(speaker);
        }

        _title = new TextBlock
        {
            Text = Caption(_theme.TitleText),
            FontFamily = Font(),
            FontSize = _theme.FontSize,
            FontWeight = FontWeights.Bold,
            Foreground = _theme.Brush(_theme.TitleBarTextColor, "#FFFFFF"),
            VerticalAlignment = System.Windows.VerticalAlignment.Center,
            Margin = new Thickness(_theme.TitleBarIcon ? 6 : 2, 0, 0, 1),
            // Der weiche Schatten unter der Schrift gehoert zum Look -- ohne
            // ihn wirkt die Leiste flach.
            Effect = new DropShadowEffect
            {
                Color = Colors.Black, BlurRadius = 3, ShadowDepth = 1, Direction = 315, Opacity = 0.55,
            },
        };
        Grid.SetColumn(_title, 1);
        content.Children.Add(_title);

        if (_theme.TitleBarButton)
        {
            var close = BuildCloseButton();
            Grid.SetColumn(close, 2);
            content.Children.Add(close);
        }

        var layers = new Grid();
        layers.Children.Add(new Rectangle { Fill = Gloss(), IsHitTestVisible = false });
        layers.Children.Add(content);

        return new Border
        {
            Height = _theme.TitleBarHeight,
            Background = CaptionBrush(_theme),
            CornerRadius = new CornerRadius(r, r, 0, 0),
            Child = layers,
        };
    }

    /// <summary>Verlauf der Titelleiste. Das Auswahlfenster benutzt denselben,
    /// damit beide Fenster zusammenpassen.</summary>
    internal static Brush CaptionBrush(Theme theme)
    {
        var from = Theme.ParseColor(theme.TitleBarColor, Color.FromRgb(0x0A, 0x55, 0xD6));
        if (string.IsNullOrWhiteSpace(theme.TitleBarColorEnd))
        {
            var flat = new SolidColorBrush(from);
            flat.Freeze();
            return flat;
        }
        var brush = new LinearGradientBrush(from, Theme.ParseColor(theme.TitleBarColorEnd, from),
            new Point(0, 0), new Point(1, 0));
        brush.Freeze();
        return brush;
    }

    /// <summary>Der Glanz ueber der Titelleiste: hell oben, ein Hauch Schatten
    /// unten. Liegt als Schicht darueber und passt damit zu jeder Farbe.</summary>
    internal static Brush Gloss()
    {
        var b = new LinearGradientBrush { StartPoint = new Point(0, 0), EndPoint = new Point(0, 1) };
        b.GradientStops.Add(new GradientStop(Color.FromArgb(0x62, 255, 255, 255), 0));
        b.GradientStops.Add(new GradientStop(Color.FromArgb(0x18, 255, 255, 255), 0.45));
        b.GradientStops.Add(new GradientStop(Color.FromArgb(0x00, 255, 255, 255), 0.52));
        b.GradientStops.Add(new GradientStop(Color.FromArgb(0x2A, 0, 0, 0), 1));
        b.Freeze();
        return b;
    }

    /// <summary>Lautsprecher mit zwei Schallbogen -- bei Stumm wird daraus ein
    /// rotes Kreuz.</summary>
    private UIElement BuildSpeaker()
    {
        var ink = _theme.Brush(_theme.TitleBarTextColor, "#FFFFFF");
        var box = new Grid
        {
            Width = 18,
            Height = 15,
            VerticalAlignment = System.Windows.VerticalAlignment.Center,
        };
        box.Children.Add(new Path
        {
            Data = Geometry.Parse("M0.5,5 L3.5,5 L7.5,1 L7.5,14 L3.5,10 L0.5,10 Z"),
            Fill = ink,
        });
        _waves = new Path
        {
            Data = Geometry.Parse("M10,4.5 A3.5,3.5 0 0 1 10,10.5 M12.5,2 A6.5,6.5 0 0 1 12.5,13"),
            Stroke = ink,
            StrokeThickness = 1.3,
        };
        box.Children.Add(_waves);
        _muteMark = new Path
        {
            Data = Geometry.Parse("M10,4.5 L16,10.5 M16,4.5 L10,10.5"),
            Stroke = _theme.Brush(_theme.MuteColor, "#FF4444"),
            StrokeThickness = 2,
            Visibility = Visibility.Collapsed,
        };
        box.Children.Add(_muteMark);
        return box;
    }

    /// <summary>Schliessknopf als Zierde -- die Anzeige nimmt keine Klicks an,
    /// er sitzt nur da, weil die Titelleiste sonst leer wirkt.</summary>
    private UIElement BuildCloseButton()
    {
        var c = Theme.ParseColor(_theme.TitleBarButtonColor, Color.FromRgb(0xE2, 0x54, 0x3C));
        var face = new LinearGradientBrush { StartPoint = new Point(0, 0), EndPoint = new Point(0, 1) };
        face.GradientStops.Add(new GradientStop(Mix(c, Colors.White, 0.5), 0));
        face.GradientStops.Add(new GradientStop(c, 0.5));
        face.GradientStops.Add(new GradientStop(Mix(c, Colors.Black, 0.3), 1));
        face.Freeze();

        return new Border
        {
            Width = 20,
            Height = 18,
            VerticalAlignment = System.Windows.VerticalAlignment.Center,
            Background = face,
            BorderBrush = new SolidColorBrush(Color.FromArgb(0xC0, 255, 255, 255)),
            BorderThickness = new Thickness(1),
            CornerRadius = new CornerRadius(3),
            Child = new TextBlock
            {
                Text = "\u2715",
                FontSize = 9,
                FontWeight = FontWeights.Bold,
                Foreground = System.Windows.Media.Brushes.White,
                HorizontalAlignment = System.Windows.HorizontalAlignment.Center,
                VerticalAlignment = System.Windows.VerticalAlignment.Center,
            },
        };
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

    /// <summary>Fortschrittsbloecke in einer vertieften Rinne -- die
    /// Fortschrittsanzeige von Windows XP. Anders als bei "blocks" haben alle
    /// Bloecke dieselbe Farbe, dafuer einen Verlauf von oben nach unten.</summary>
    private void BuildChunks(Panel host)
    {
        _chunks = true;
        _blocks = new UniformGrid { Rows = 1, Columns = Math.Max(4, _theme.BlockCount) };
        for (int i = 0; i < _blocks.Columns; i++)
        {
            // Die Luecke sitzt rechts an jedem Block -- zusammen mit der
            // Polsterung der Rinne ergibt das den gleichmaessigen Abstand.
            _blocks.Children.Add(new Rectangle
            {
                Margin = new Thickness(0, 0, 2, 0),
                Fill = _theme.Brush(_theme.EmptyColor, "#FFFFFF"),
            });
        }

        host.Children.Add(new Border
        {
            Background = _theme.Brush(_theme.GrooveColor, "#FFFFFF"),
            BorderBrush = _theme.Brush(_theme.GrooveBorderColor, "#7F9DB9"),
            BorderThickness = new Thickness(1),
            Padding = new Thickness(2, 2, 0, 2),
            Child = _blocks,
        });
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
        if (_theme.TitleBar)
        {
            // In der Titelleiste bleibt die Schrift hell: Rot auf Blau waere
            // kaum zu lesen. Dass der Ton aus ist, sagen das Wort und das
            // rote Kreuz am Lautsprecher.
            if (_waves != null) _waves.Visibility = _muted ? Visibility.Collapsed : Visibility.Visible;
            if (_muteMark != null) _muteMark.Visibility = _muted ? Visibility.Visible : Visibility.Collapsed;
        }
        else
        {
            _title.Foreground = _muted ? muteBrush : _theme.Brush(_theme.TitleColor, "#00FFFF");
        }
        _value.Foreground = _muted ? muteBrush : _theme.Brush(_theme.ValueColor, "#FFFF00");
        if (_theme.Glow)
        {
            // Der Schatten in der Titelleiste gehoert zum Fensterlook und darf
            // nicht vom Neonschein ueberschrieben werden.
            if (!_theme.TitleBar)
                _title.Effect = new DropShadowEffect { Color = ((SolidColorBrush)_title.Foreground).Color, BlurRadius = 12, ShadowDepth = 0 };
            _value.Effect = new DropShadowEffect { Color = ((SolidColorBrush)_value.Foreground).Color, BlurRadius = 12, ShadowDepth = 0 };
        }

        if (_blocks != null)
        {
            if (_chunks) RenderChunks();
            else RenderBlocks();
        }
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

    /// <summary>Alle gefuellten Bloecke gleich, mit Verlauf von oben nach
    /// unten -- ein Pinsel fuer alle, das spart Arbeit bei jedem Tastendruck.</summary>
    private void RenderChunks()
    {
        var blocks = _blocks!;
        int n = blocks.Children.Count;
        int lit = (int)Math.Round(_level * n);

        var top = _muted
            ? Theme.ParseColor(_theme.MuteColor, Colors.Red)
            : Theme.ParseColor(_theme.FillColor, Colors.LimeGreen);
        var bottom = !_muted && !string.IsNullOrWhiteSpace(_theme.FillColorEnd)
            ? Theme.ParseColor(_theme.FillColorEnd, top)
            : Mix(top, Colors.Black, 0.3);

        var fill = ChunkBrush(top, bottom);
        var empty = _theme.Brush(_theme.EmptyColor, "#FFFFFF");
        for (int i = 0; i < n; i++) ((Rectangle)blocks.Children[i]).Fill = i < lit ? fill : empty;
    }

    /// <summary>Ein Block von oben nach unten: heller Glanz, Farbe, dunkler
    /// Fuss -- die gewoelbte Kachel aus dem XP-Fortschrittsbalken.</summary>
    private static Brush ChunkBrush(Color top, Color bottom)
    {
        var b = new LinearGradientBrush { StartPoint = new Point(0, 0), EndPoint = new Point(0, 1) };
        b.GradientStops.Add(new GradientStop(Mix(top, Colors.White, 0.55), 0));
        b.GradientStops.Add(new GradientStop(top, 0.45));
        b.GradientStops.Add(new GradientStop(bottom, 1));
        b.Freeze();
        return b;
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
