using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Markup;
using System.Windows.Media;
using System.Windows.Media.Effects;
using System.Windows.Shell;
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

    // Liste und Einstellungskasten werden bei jedem Neuaufbau NEU angelegt.
    // Wiederverwenden geht nicht: ein Element darf nur an einem Geruest
    // haengen, und Rebuild() baut das Geruest komplett neu.
    private StackPanel _list = new();
    private Border _settingsHost = new();
    private bool _switchingLang;

    // Windows zieht um jedes Fenster einen eigenen Rahmen. Bei einem randlosen
    // Fenster bleibt davon oben ein Strich im Fenster stehen -- der laesst sich
    // nicht wegfaerben, sondern nur abbestellen: WindowChrome mit
    // GlassFrameThickness 0 haelt den Rahmen komplett aus dem Fenster heraus.
    // Die DWM-Schalter setzen zusaetzlich die Randfarbe auf "keine" und halten
    // die Ecken dunkel -- fuer den Rand ausserhalb des Fensters.
    private const int DwmDarkMode = 20;
    private const int DwmCornerPreference = 33;
    private const int DwmCornerRound = 2;
    private const int DwmBorderColor = 34;
    private const uint DwmColorNone = 0xFFFFFFFE;

    [DllImport("dwmapi.dll")]
    private static extern int DwmSetWindowAttribute(IntPtr hwnd, int attribute, ref int value, int size);

    public ThemeWindow()
    {
        SourceInitialized += (_, _) => DropSystemBorder();
        Width = 600;
        Height = 700;
        // Titelleiste, Kopfzeile, Einstellungen und Knopfreihe brauchen zusammen
        // rund 340 Punkte. Wird das Fenster kleiner gezogen, quetscht WPF diese
        // festen Teile ineinander -- deshalb eine Untergrenze mit Luft fuer die
        // Liste.
        MinWidth = 460;
        MinHeight = 580;
        WindowStyle = WindowStyle.None;      // eigene Titelleiste, siehe BuildTitleBar
        ResizeMode = ResizeMode.CanResize;
        WindowStartupLocation = WindowStartupLocation.CenterScreen;

        // Ohne Glasrahmen ist der Strich oben wirklich weg. Groesse aendern
        // geht weiter: dafuer sorgt der unsichtbare Ziehrand.
        WindowChrome.SetWindowChrome(this, new WindowChrome
        {
            CaptionHeight = 0,                          // Titelleiste faengt die Maus selbst
            GlassFrameThickness = new Thickness(0),
            ResizeBorderThickness = new Thickness(6),
            CornerRadius = new CornerRadius(0),
            UseAeroCaptionButtons = false,
        });

        Rebuild();
    }

    /// <summary>Randfarbe abbestellen und die Fensterecken dunkel halten --
    /// das betrifft den Rand *ausserhalb* des Fensters. Aeltere
    /// Windows-Fassungen kennen die Schalter nicht, dann passiert einfach
    /// nichts.</summary>
    private void DropSystemBorder()
    {
        var hwnd = new System.Windows.Interop.WindowInteropHelper(this).Handle;
        if (hwnd == IntPtr.Zero) return;

        int none = unchecked((int)DwmColorNone);
        DwmSetWindowAttribute(hwnd, DwmBorderColor, ref none, sizeof(int));

        // Ohne Systemrahmen rundet Windows die Ecken nicht mehr von selbst --
        // hier wieder anfordern, sonst steht ein eckiger Kasten auf dem
        // Bildschirm.
        int round = DwmCornerRound;
        DwmSetWindowAttribute(hwnd, DwmCornerPreference, ref round, sizeof(int));

        int dark = Luminance(_bg) > 0.55 ? 0 : 1;
        DwmSetWindowAttribute(hwnd, DwmDarkMode, ref dark, sizeof(int));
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

        _list = new StackPanel { Margin = new Thickness(16, 4, 16, 12) };
        _settingsHost = new Border();

        var root = new Grid();
        root.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });   // Titelleiste
        root.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });   // Kopfzeile
        root.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
        root.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });   // Einstellungen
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
            ClipToBounds = true,   // nie ueber den Einstellungskasten hinausmalen
            Content = _list,
        };
        Grid.SetRow(scroll, 2);
        root.Children.Add(scroll);

        _settingsHost.Margin = new Thickness(16, 0, 16, 10);
        _settingsHost.Background = new SolidColorBrush(_card);
        _settingsHost.BorderBrush = new SolidColorBrush(_edge);
        _settingsHost.BorderThickness = new Thickness(1);
        _settingsHost.CornerRadius = new CornerRadius(10);
        _settingsHost.Padding = new Thickness(14, 10, 14, 12);
        _settingsHost.ClipToBounds = true;
        Grid.SetRow(_settingsHost, 3);
        root.Children.Add(_settingsHost);
        FillSettings();

        var foot = BuildFooter(lang);
        Grid.SetRow(foot, 4);
        root.Children.Add(foot);

        Content = root;
        ReloadList();
        DropSystemBorder();   // nach einem Themewechsel kann die Linie anders wollen
    }

    /// <summary>Eigene Titelleiste: Name links, Verkleinern und Schliessen
    /// rechts, zum Verschieben anfassbar. Bringt das Theme selbst eine
    /// Titelleiste mit (Windows XP), traegt dieses Fenster dieselbe.</summary>
    private UIElement BuildTitleBar(Lang lang)
    {
        var theme = Program.CurrentTheme;
        bool ownBar = theme.TitleBar;
        var barText = ownBar ? Theme.ParseColor(theme.TitleBarTextColor, Colors.White) : _text;

        var grid = new Grid
        {
            Background = ownBar ? BarVisual.CaptionBrush(theme) : new SolidColorBrush(Mix(_bg, _card, 0.6)),
            Height = ownBar ? Math.Max(28, theme.TitleBarHeight + 4) : double.NaN,
        };
        if (ownBar)
        {
            var gloss = new System.Windows.Shapes.Rectangle { Fill = BarVisual.Gloss(), IsHitTestVisible = false };
            Grid.SetColumnSpan(gloss, 2);   // sonst liegt der Glanz nur ueber der linken Spalte
            grid.Children.Add(gloss);
        }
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
                Fill = new SolidColorBrush(ownBar ? barText : _accent),
                VerticalAlignment = System.Windows.VerticalAlignment.Bottom,
            });
        }
        name.Children.Add(mark);
        name.Children.Add(new TextBlock
        {
            Text = lang.WindowTitle,
            Foreground = new SolidColorBrush(barText),
            FontFamily = _titleFont,
            FontSize = 13,
            FontWeight = FontWeights.SemiBold,
            VerticalAlignment = System.Windows.VerticalAlignment.Center,
            Effect = ownBar
                ? new DropShadowEffect { Color = Colors.Black, BlurRadius = 3, ShadowDepth = 1, Direction = 315, Opacity = 0.55 }
                : null,
        });
        Grid.SetColumn(name, 0);
        grid.Children.Add(name);

        var chrome = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = System.Windows.VerticalAlignment.Center };
        chrome.Children.Add(ChromeButton("–", () => WindowState = WindowState.Minimized, ownBar ? barText : (Color?)null));
        chrome.Children.Add(ChromeButton("✕", Close, ownBar ? barText : (Color?)null));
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

    /// <summary>Fusszeile: die Knoepfe, rechtsbuendig und umbruchfaehig.</summary>
    private UIElement BuildFooter(Lang lang)
    {
        var buttons = new WrapPanel
        {
            Margin = new Thickness(16, 0, 16, 14),
            HorizontalAlignment = System.Windows.HorizontalAlignment.Right,
        };
        buttons.Children.Add(FlatButton(lang.WindowDuplicate, () => Program.DuplicateTheme(Program.CurrentThemeId)));
        buttons.Children.Add(FlatButton(lang.WindowOpenFolder, Program.OpenThemeFolder));
        buttons.Children.Add(FlatButton(lang.WindowReload, ReloadList));
        buttons.Children.Add(FlatButton(lang.WindowClose, Close));
        return buttons;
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

    private Button ChromeButton(string glyph, Action onClick, Color? ink = null)
    {
        var b = new Button { Content = glyph, Style = (Style)Resources["Chrome"] };
        // Auf einer farbigen Titelleiste braucht das Zeichen deren Schriftfarbe,
        // sonst verschwindet es im Verlauf.
        if (ink != null) b.Foreground = new SolidColorBrush(ink.Value);
        b.Click += (_, _) => onClick();
        return b;
    }

    /// <summary>Anklickbares Wort in Pillenform -- die aktive Wahl ist gefuellt.</summary>
    private Border Chip(string text, bool active, Action onClick)
    {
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
                Text = text,
                FontSize = 12,
                Foreground = new SolidColorBrush(active ? _accent : _dim),
                FontWeight = active ? FontWeights.SemiBold : FontWeights.Normal,
            },
        };
        chip.MouseLeftButtonUp += (_, _) => onClick();
        return chip;
    }

    private UIElement LangChip(Lang l)
    {
        string id = l.Id;
        return Chip(l.DisplayName, id == Program.CurrentLangId, () =>
        {
            if (_switchingLang || id == Program.CurrentLangId) return;
            _switchingLang = true;
            Program.ApplyLanguage(id);   // ruft Rebuild() zurueck
            _switchingLang = false;
        });
    }

    /// <summary>Ein Schalter zum Anklicken: Kaestchen mit Haken plus Beschriftung.</summary>
    private UIElement Toggle(string text, bool on, Action<bool> set)
    {
        var box = new Border
        {
            Width = 16,
            Height = 16,
            CornerRadius = new CornerRadius(4),
            Background = new SolidColorBrush(on ? _accent : _bg),
            BorderBrush = new SolidColorBrush(on ? _accent : _edge),
            BorderThickness = new Thickness(1),
            Margin = new Thickness(0, 0, 8, 0),
            VerticalAlignment = System.Windows.VerticalAlignment.Center,
            Child = new TextBlock
            {
                Text = on ? "✓" : "",
                FontSize = 11,
                FontWeight = FontWeights.Bold,
                Foreground = new SolidColorBrush(Luminance(_accent) > 0.55 ? Colors.Black : Colors.White),
                HorizontalAlignment = System.Windows.HorizontalAlignment.Center,
                VerticalAlignment = System.Windows.VerticalAlignment.Center,
            },
        };

        var row = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            Margin = new Thickness(0, 0, 18, 6),
            Cursor = Cursors.Hand,
            Background = System.Windows.Media.Brushes.Transparent,   // sonst faengt nur die Schrift den Klick
        };
        row.Children.Add(box);
        row.Children.Add(new TextBlock
        {
            Text = text,
            FontSize = 12,
            Foreground = new SolidColorBrush(on ? _text : _dim),
            VerticalAlignment = System.Windows.VerticalAlignment.Center,
        });
        row.MouseLeftButtonUp += (_, _) => { set(!on); FillSettings(); };
        return row;
    }

    /// <summary>Der Einstellungsbereich unter der Liste. Er wird fuer sich neu
    /// gefuellt, damit ein Klick nicht die Bildlaufstelle der Liste verwirft.</summary>
    private void FillSettings()
    {
        var lang = Program.Language;
        var box = new StackPanel();

        box.Children.Add(new TextBlock
        {
            Text = lang.WindowSettings,
            Foreground = new SolidColorBrush(_dim),
            FontSize = 11,
            FontWeight = FontWeights.SemiBold,
            Margin = new Thickness(0, 0, 0, 8),
        });

        var toggles = new WrapPanel();
        toggles.Children.Add(Toggle(lang.SettingAutostart, Program.AutostartEnabled, Program.SetAutostart));
        toggles.Children.Add(Toggle(lang.SettingHook, Program.HookEnabled, Program.SetHook));
        toggles.Children.Add(Toggle(lang.SettingExternal, Program.ShowOnExternal, Program.SetShowOnExternal));
        box.Children.Add(toggles);

        var screen = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 2, 0, 0) };
        screen.Children.Add(new TextBlock
        {
            Text = lang.SettingScreen,
            Foreground = new SolidColorBrush(_dim),
            FontSize = 12,
            VerticalAlignment = System.Windows.VerticalAlignment.Center,
        });
        bool mouse = Program.ScreenChoice.Equals("mouse", StringComparison.OrdinalIgnoreCase);
        screen.Children.Add(Chip(lang.ScreenPrimary, !mouse, () => { Program.SetScreen("primary"); FillSettings(); }));
        screen.Children.Add(Chip(lang.ScreenMouse, mouse, () => { Program.SetScreen("mouse"); FillSettings(); }));
        box.Children.Add(screen);

        string hotkey = Program.CycleHotkey;
        if (!string.IsNullOrWhiteSpace(hotkey))
        {
            box.Children.Add(new TextBlock
            {
                Text = Lang.Fill(lang.WindowHotkeyHint, "hotkey", hotkey),
                Foreground = new SolidColorBrush(Blend(_dim, _bg, 0.3)),
                FontSize = 11,
                Margin = new Thickness(0, 9, 0, 0),
                TextWrapping = TextWrapping.Wrap,
            });
        }

        _settingsHost.Child = box;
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
