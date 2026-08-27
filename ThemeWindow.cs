using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Markup;
using System.Windows.Media;
using System.Windows.Media.Effects;
using Brush = System.Windows.Media.Brush;
using Button = System.Windows.Controls.Button;
using Color = System.Windows.Media.Color;
using FontFamily = System.Windows.Media.FontFamily;

namespace Windows11SoundbarChanger;

/// <summary>
/// Auswahlfenster fuer Themes und Sprache. Es traegt die Farben des gerade
/// gewaehlten Themes: Hintergrund, Akzent, Schrift und Leuchten kommen aus
/// derselben JSON-Datei wie die Leiste selbst. Wer umschaltet, sieht das
/// Fenster mitwechseln.
///
/// Titelleiste, Knoepfe und Bildlaufleiste sind selbst gebaut -- die von
/// Windows waeren hellgrau und wuerden jedes Theme kaputtmachen.
/// </summary>
internal sealed class ThemeWindow : Window
{
    // Farbtafel, aus dem aktiven Theme abgeleitet
    private Color _bg, _card, _cardHi, _edge, _accent, _text, _dim;
    private bool _glow;
    private FontFamily _titleFont = new("Segoe UI");

    private readonly StackPanel _list = new() { Margin = new Thickness(16, 4, 16, 12) };
    private bool _switchingLang;

    public ThemeWindow()
    {
        Width = 600;
        Height = 700;
        MinWidth = 420;
        MinHeight = 360;
        WindowStyle = WindowStyle.None;      // eigene Titelleiste, siehe BuildTitleBar
        ResizeMode = ResizeMode.CanResize;
        WindowStartupLocation = WindowStartupLocation.CenterScreen;
        Rebuild();
    }

    // ── Farben aus dem Theme ────────────────────────────────────────────
    private void ReadPalette()
    {
        var theme = Program.CurrentTheme;
        _glow = theme.Glow;
        _titleFont = new FontFamily(theme.FontFamily + ", Segoe UI");

        var raw = Theme.ParseColor(theme.Background, Color.FromRgb(0x0E, 0x0F, 0x12));
        bool light = Luminance(raw) > 0.55;
        // Sehr dunkle Themes bekommen einen Hauch Aufhellung, sonst verschwinden
        // die Karten im Schwarz.
        _bg = light ? Mix(raw, Colors.White, 0.15) : Mix(raw, Colors.White, 0.04);
        _card = light ? Mix(_bg, Colors.Black, 0.06) : Mix(_bg, Colors.White, 0.06);
        _cardHi = light ? Mix(_bg, Colors.Black, 0.11) : Mix(_bg, Colors.White, 0.11);
        _accent = PickAccent(theme);
        _edge = Mix(_card, _accent, 0.22);
        _text = light ? Mix(Colors.Black, _accent, 0.15) : Mix(Colors.White, _accent, 0.12);
        _dim = Mix(_text, _bg, 0.45);
    }

    /// <summary>Die Akzentfarbe muss sich vom Hintergrund abheben. Themes wie
    /// "Schlicht" haben einen fast unsichtbaren Rahmen -- dann nimmt das
    /// Fenster lieber die Balkenfarbe, und notfalls hellt es auf.</summary>
    private Color PickAccent(Theme theme)
    {
        var border = Theme.ParseColor(theme.BorderColor, Color.FromRgb(0x6F, 0xD1, 0x8C));
        if (Contrast(border, _bg) >= 2.2) return border;

        var fill = Theme.ParseColor(theme.FillColor, border);
        if (Contrast(fill, _bg) >= 2.2) return fill;

        var candidate = border;
        for (int i = 0; i < 12 && Contrast(candidate, _bg) < 2.2; i++)
            candidate = Luminance(_bg) > 0.5 ? Mix(candidate, Colors.Black, 0.15) : Mix(candidate, Colors.White, 0.15);
        return candidate;
    }

    /// <summary>Helligkeitsverhaeltnis zweier Farben (wie in den
    /// Barrierefreiheits-Regeln): 1 = gleich hell, 21 = Schwarz auf Weiss.</summary>
    private static double Contrast(Color a, Color b)
    {
        double la = Luminance(a), lb = Luminance(b);
        return (Math.Max(la, lb) + 0.05) / (Math.Min(la, lb) + 0.05);
    }

    /// <summary>Knoepfe und Bildlaufleiste im Theme-Look. Als XAML gebaut,
    /// weil Vorlagen im C#-Code sonst unlesbar werden.</summary>
    private ResourceDictionary BuildStyles()
    {
        string xaml = Styles
            .Replace("__TEXT__", Hex(_text))
            .Replace("__DIM__", Hex(_dim))
            .Replace("__CARD__", Hex(_card))
            .Replace("__CARDHI__", Hex(_cardHi))
            .Replace("__EDGE__", Hex(_edge))
            .Replace("__ACCENT__", Hex(_accent));
        return (ResourceDictionary)XamlReader.Parse(xaml);
    }

    private const string Styles = """
<ResourceDictionary xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
                    xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml">
  <Style x:Key="Flat" TargetType="Button">
    <Setter Property="Foreground" Value="__TEXT__"/>
    <Setter Property="Background" Value="__CARD__"/>
    <Setter Property="Padding" Value="14,7,14,7"/>
    <Setter Property="FontSize" Value="13"/>
    <Setter Property="Cursor" Value="Hand"/>
    <Setter Property="Template">
      <Setter.Value>
        <ControlTemplate TargetType="Button">
          <Border x:Name="b" Background="{TemplateBinding Background}" BorderBrush="__EDGE__"
                  BorderThickness="1" CornerRadius="7" Padding="{TemplateBinding Padding}">
            <ContentPresenter HorizontalAlignment="Center" VerticalAlignment="Center"/>
          </Border>
          <ControlTemplate.Triggers>
            <Trigger Property="IsMouseOver" Value="True">
              <Setter TargetName="b" Property="Background" Value="__CARDHI__"/>
              <Setter TargetName="b" Property="BorderBrush" Value="__ACCENT__"/>
            </Trigger>
            <Trigger Property="IsPressed" Value="True">
              <Setter TargetName="b" Property="Background" Value="__EDGE__"/>
            </Trigger>
          </ControlTemplate.Triggers>
        </ControlTemplate>
      </Setter.Value>
    </Setter>
  </Style>

  <Style x:Key="Chrome" TargetType="Button">
    <Setter Property="Foreground" Value="__DIM__"/>
    <Setter Property="Width" Value="42"/>
    <Setter Property="Height" Value="34"/>
    <Setter Property="FontSize" Value="13"/>
    <Setter Property="Cursor" Value="Hand"/>
    <Setter Property="Template">
      <Setter.Value>
        <ControlTemplate TargetType="Button">
          <Border x:Name="b" Background="Transparent">
            <ContentPresenter HorizontalAlignment="Center" VerticalAlignment="Center"/>
          </Border>
          <ControlTemplate.Triggers>
            <Trigger Property="IsMouseOver" Value="True">
              <Setter TargetName="b" Property="Background" Value="__CARDHI__"/>
              <Setter Property="Foreground" Value="__TEXT__"/>
            </Trigger>
          </ControlTemplate.Triggers>
        </ControlTemplate>
      </Setter.Value>
    </Setter>
  </Style>

  <Style TargetType="ScrollBar">
    <Setter Property="Width" Value="11"/>
    <Setter Property="Background" Value="Transparent"/>
    <Setter Property="Template">
      <Setter.Value>
        <ControlTemplate TargetType="ScrollBar">
          <Grid Background="Transparent">
            <Track x:Name="PART_Track" IsDirectionReversed="True">
              <Track.Thumb>
                <Thumb>
                  <Thumb.Template>
                    <ControlTemplate TargetType="Thumb">
                      <Border Background="__EDGE__" CornerRadius="4" Margin="3,2,3,2"/>
                    </ControlTemplate>
                  </Thumb.Template>
                </Thumb>
              </Track.Thumb>
              <Track.IncreaseRepeatButton>
                <RepeatButton Command="ScrollBar.PageDownCommand" Opacity="0" Focusable="False"/>
              </Track.IncreaseRepeatButton>
              <Track.DecreaseRepeatButton>
                <RepeatButton Command="ScrollBar.PageUpCommand" Opacity="0" Focusable="False"/>
              </Track.DecreaseRepeatButton>
            </Track>
          </Grid>
        </ControlTemplate>
      </Setter.Value>
    </Setter>
  </Style>
</ResourceDictionary>
""";

    // ── Aufbau ──────────────────────────────────────────────────────────
    /// <summary>Baut das ganze Fenster neu -- nach Theme- oder Sprachwechsel,
    /// denn dann stimmen weder Farben noch Beschriftungen mehr.</summary>
    public void Rebuild()
    {
        ReadPalette();
        var lang = Program.Language;

        Title = lang.WindowTitle;
        Background = new SolidColorBrush(_bg);
        Resources = BuildStyles();

        var root = new Grid();
        root.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });   // Titelleiste
        root.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });   // Kopfzeile
        root.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
        root.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });   // Fusszeile

        var bar = BuildTitleBar(lang);
        Grid.SetRow(bar, 0);
        root.Children.Add(bar);

        var head = BuildHeader(lang);
        Grid.SetRow(head, 1);
        root.Children.Add(head);

        var scroll = new ScrollViewer
        {
            VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
            Padding = new Thickness(0),
            Content = _list,
        };
        Grid.SetRow(scroll, 2);
        root.Children.Add(scroll);

        var foot = BuildFooter(lang);
        Grid.SetRow(foot, 3);
        root.Children.Add(foot);

        Content = root;
        ReloadList();
    }

    /// <summary>Eigene Titelleiste: Name links, Verkleinern und Schliessen
    /// rechts, zum Verschieben anfassbar.</summary>
    private UIElement BuildTitleBar(Lang lang)
    {
        var grid = new Grid { Background = new SolidColorBrush(Mix(_bg, _card, 0.6)) };
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

        var name = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            Margin = new Thickness(14, 0, 0, 0),
            VerticalAlignment = System.Windows.VerticalAlignment.Center,
        };
        // Drei Balken als Zeichen -- dasselbe Motiv wie das Symbol im Infobereich
        var mark = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 0, 9, 0), VerticalAlignment = System.Windows.VerticalAlignment.Center };
        double[] hs = { 8, 14, 11 };
        foreach (double h in hs)
        {
            mark.Children.Add(new System.Windows.Shapes.Rectangle
            {
                Width = 3,
                Height = h,
                Margin = new Thickness(1, 0, 1, 0),
                Fill = new SolidColorBrush(_accent),
                VerticalAlignment = System.Windows.VerticalAlignment.Bottom,
            });
        }
        name.Children.Add(mark);
        name.Children.Add(new TextBlock
        {
            Text = lang.WindowTitle,
            Foreground = new SolidColorBrush(_text),
            FontFamily = _titleFont,
            FontSize = 13,
            FontWeight = FontWeights.SemiBold,
            VerticalAlignment = System.Windows.VerticalAlignment.Center,
        });
        Grid.SetColumn(name, 0);
        grid.Children.Add(name);

        var chrome = new StackPanel { Orientation = Orientation.Horizontal };
        chrome.Children.Add(ChromeButton("–", () => WindowState = WindowState.Minimized));
        chrome.Children.Add(ChromeButton("✕", Close));
        Grid.SetColumn(chrome, 1);
        grid.Children.Add(chrome);

        grid.MouseLeftButtonDown += (_, e) =>
        {
            if (e.ButtonState == MouseButtonState.Pressed)
            {
                try { DragMove(); } catch (InvalidOperationException) { /* Klick kam zu spaet */ }
            }
        };
        return grid;
    }

    /// <summary>Kopfzeile: Hinweis links, Sprachen als anklickbare Woerter rechts.</summary>
    private UIElement BuildHeader(Lang lang)
    {
        var head = new Grid { Margin = new Thickness(16, 14, 16, 10) };
        head.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        head.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

        var hint = new TextBlock
        {
            Text = lang.WindowHint,
            Foreground = new SolidColorBrush(_dim),
            FontSize = 13,
            TextWrapping = TextWrapping.Wrap,
            VerticalAlignment = System.Windows.VerticalAlignment.Center,
            Margin = new Thickness(0, 0, 12, 0),
        };
        Grid.SetColumn(hint, 0);
        head.Children.Add(hint);

        var langs = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = System.Windows.VerticalAlignment.Center };
        langs.Children.Add(new TextBlock
        {
            Text = lang.WindowLanguage,
            Foreground = new SolidColorBrush(_dim),
            FontSize = 12,
            Margin = new Thickness(0, 0, 8, 0),
            VerticalAlignment = System.Windows.VerticalAlignment.Center,
        });
        foreach (var l in Program.AllLangs()) langs.Children.Add(LangChip(l));
        Grid.SetColumn(langs, 1);
        head.Children.Add(langs);

        return head;
    }

    /// <summary>Fusszeile: Knoepfe rechts, Tastenkuerzel-Hinweis links.</summary>
    private UIElement BuildFooter(Lang lang)
    {
        var foot = new Grid { Margin = new Thickness(16, 4, 16, 14) };
        foot.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        foot.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

        string hotkey = Program.CycleHotkey;
        if (!string.IsNullOrWhiteSpace(hotkey))
        {
            var hint = new TextBlock
            {
                Text = Lang.Fill(lang.WindowHotkeyHint, "hotkey", hotkey),
                Foreground = new SolidColorBrush(_dim),
                FontSize = 12,
                VerticalAlignment = System.Windows.VerticalAlignment.Center,
                TextWrapping = TextWrapping.Wrap,
            };
            Grid.SetColumn(hint, 0);
            foot.Children.Add(hint);
        }

        var buttons = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = System.Windows.HorizontalAlignment.Right };
        buttons.Children.Add(FlatButton(lang.WindowOpenFolder, Program.OpenThemeFolder));
        buttons.Children.Add(FlatButton(lang.WindowReload, ReloadList));
        buttons.Children.Add(FlatButton(lang.WindowClose, Close));
        Grid.SetColumn(buttons, 1);
        foot.Children.Add(buttons);

        return foot;
    }

    // ── Bausteine ───────────────────────────────────────────────────────
    private Button FlatButton(string text, Action onClick)
    {
        var b = new Button
        {
            Content = text,
            Margin = new Thickness(8, 0, 0, 0),
            Style = (Style)Resources["Flat"],
        };
        b.Click += (_, _) => onClick();
        return b;
    }

    private Button ChromeButton(string glyph, Action onClick)
    {
        var b = new Button { Content = glyph, Style = (Style)Resources["Chrome"] };
        b.Click += (_, _) => onClick();
        return b;
    }

    /// <summary>Sprache als kleines anklickbares Wort -- die aktive ist gefuellt.</summary>
    private UIElement LangChip(Lang l)
    {
        bool active = l.Id == Program.CurrentLangId;
        var chip = new Border
        {
            Background = new SolidColorBrush(active ? Blend(_accent, _bg, 0.78) : _card),
            BorderBrush = new SolidColorBrush(active ? _accent : _edge),
            BorderThickness = new Thickness(1),
            CornerRadius = new CornerRadius(999),
            Padding = new Thickness(11, 4, 11, 5),
            Margin = new Thickness(6, 0, 0, 0),
            Cursor = Cursors.Hand,
            Child = new TextBlock
            {
                Text = l.DisplayName,
                FontSize = 12,
                Foreground = new SolidColorBrush(active ? _accent : _dim),
                FontWeight = active ? FontWeights.SemiBold : FontWeights.Normal,
            },
        };
        string id = l.Id;
        chip.MouseLeftButtonUp += (_, _) =>
        {
            if (_switchingLang || id == Program.CurrentLangId) return;
            _switchingLang = true;
            Program.ApplyLanguage(id);   // ruft Rebuild() zurueck
            _switchingLang = false;
        };
        return chip;
    }

    /// <summary>Nur die Theme-Liste neu aufbauen -- nach Klick oder wenn
    /// jemand eine Datei im Ordner geaendert hat.</summary>
    public void ReloadList()
    {
        var lang = Program.Language;
        _list.Children.Clear();
        string active = Program.CurrentThemeId;

        foreach (var theme in Program.AllThemes())
        {
            bool isActive = theme.Id == active;

            var card = new Border
            {
                Background = new SolidColorBrush(isActive ? _cardHi : _card),
                BorderBrush = new SolidColorBrush(isActive ? _accent : _edge),
                BorderThickness = new Thickness(isActive ? 2 : 1),
                CornerRadius = new CornerRadius(10),
                Padding = new Thickness(14, 12, 14, 14),
                Margin = new Thickness(0, 0, 0, 12),
                Cursor = Cursors.Hand,
                Tag = theme.Id,
            };
            if (isActive && _glow)
            {
                card.Effect = new DropShadowEffect
                {
                    Color = _accent, BlurRadius = 18, ShadowDepth = 0, Opacity = 0.45,
                };
            }

            var rows = new StackPanel();

            var headline = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 0, 0, 6) };
            headline.Children.Add(new TextBlock
            {
                Text = theme.DisplayName,
                Foreground = new SolidColorBrush(isActive ? _accent : _text),
                FontFamily = _titleFont,
                FontWeight = FontWeights.SemiBold,
                FontSize = 15,
            });
            if (isActive)
            {
                headline.Children.Add(new TextBlock
                {
                    Text = "  ● " + lang.WindowActive,
                    Foreground = new SolidColorBrush(_accent),
                    FontSize = 12,
                    VerticalAlignment = System.Windows.VerticalAlignment.Center,
                });
            }
            rows.Children.Add(headline);

            if (!string.IsNullOrWhiteSpace(theme.Description))
            {
                rows.Children.Add(new TextBlock
                {
                    Text = theme.Description,
                    Foreground = new SolidColorBrush(_dim),
                    FontSize = 12,
                    Margin = new Thickness(0, 0, 0, 10),
                    TextWrapping = TextWrapping.Wrap,
                });
            }

            var preview = new BarVisual(theme, lang) { Width = theme.Width, Height = theme.Height };
            preview.SetLevel(0.62, false);
            rows.Children.Add(new Viewbox
            {
                Child = preview,
                Stretch = Stretch.Uniform,
                MaxHeight = 96,
                HorizontalAlignment = System.Windows.HorizontalAlignment.Left,
            });

            rows.Children.Add(new TextBlock
            {
                Text = lang.WindowFile + ": themes\\" + theme.Id + ".json",
                Foreground = new SolidColorBrush(Blend(_dim, _bg, 0.35)),
                FontSize = 11,
                Margin = new Thickness(0, 10, 0, 0),
            });

            card.Child = rows;
            card.MouseEnter += (_, _) =>
            {
                if (!isActive)
                {
                    card.Background = new SolidColorBrush(_cardHi);
                    card.BorderBrush = new SolidColorBrush(Blend(_accent, _edge, 0.6));
                }
            };
            card.MouseLeave += (_, _) =>
            {
                if (!isActive)
                {
                    card.Background = new SolidColorBrush(_card);
                    card.BorderBrush = new SolidColorBrush(_edge);
                }
            };
            card.MouseLeftButtonUp += (s, _) =>
            {
                if (s is Border b && b.Tag is string id) Program.ApplyTheme(id);
            };
            _list.Children.Add(card);
        }

        if (_list.Children.Count == 0)
        {
            _list.Children.Add(new TextBlock
            {
                Text = lang.WindowNoThemes,
                Foreground = new SolidColorBrush(_dim),
                TextWrapping = TextWrapping.Wrap,
            });
        }
    }

    // ── Farbrechnerei ───────────────────────────────────────────────────
    private static Color Mix(Color a, Color b, double t) => Color.FromRgb(
        (byte)(a.R + (b.R - a.R) * t),
        (byte)(a.G + (b.G - a.G) * t),
        (byte)(a.B + (b.B - a.B) * t));

    /// <summary>Wie Mix, nur andersherum gelesen: t=0.8 heisst "achtel Richtung b".</summary>
    private static Color Blend(Color a, Color b, double t) => Mix(a, b, t);

    private static double Luminance(Color c) => (0.2126 * c.R + 0.7152 * c.G + 0.0722 * c.B) / 255.0;

    private static string Hex(Color c) => $"#{c.R:X2}{c.G:X2}{c.B:X2}";
}
