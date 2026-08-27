using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using Brush = System.Windows.Media.Brush;
using Brushes = System.Windows.Media.Brushes;
using Button = System.Windows.Controls.Button;
using Color = System.Windows.Media.Color;

namespace Windows11SoundbarChanger;

/// <summary>
/// Auswahlfenster fuer Themes und Sprache: jedes Theme mit einer echten
/// Vorschau (derselbe Baustein wie die richtige Leiste, nur kleiner).
/// Ein Klick stellt um, speichert die Wahl und zeigt die Leiste zur Probe.
/// </summary>
internal sealed class ThemeWindow : Window
{
    private static readonly Brush PageBg = new SolidColorBrush(Color.FromRgb(0x0E, 0x0F, 0x12));
    private static readonly Brush CardBg = new SolidColorBrush(Color.FromRgb(0x16, 0x18, 0x1D));
    private static readonly Brush CardEdge = new SolidColorBrush(Color.FromRgb(0x2A, 0x2D, 0x34));
    private static readonly Brush Accent = new SolidColorBrush(Color.FromRgb(0x6F, 0xD1, 0x8C));
    private static readonly Brush TextDim = new SolidColorBrush(Color.FromRgb(0x9A, 0xA0, 0xA6));

    private readonly StackPanel _list = new() { Margin = new Thickness(14, 10, 14, 10) };
    private bool _building;

    public ThemeWindow()
    {
        Width = 560;
        Height = 660;
        Background = PageBg;
        WindowStartupLocation = WindowStartupLocation.CenterScreen;
        Rebuild();
    }

    /// <summary>Baut das ganze Fenster neu auf -- nach Sprachwechsel noetig,
    /// weil dann jede Beschriftung anders heisst.</summary>
    public void Rebuild()
    {
        var lang = Program.Language;
        Title = lang.WindowTitle;

        var root = new Grid();
        root.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        root.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
        root.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });

        root.Children.Add(BuildHeader(lang));

        var scroll = new ScrollViewer
        {
            VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
            Content = _list,
        };
        Grid.SetRow(scroll, 1);
        root.Children.Add(scroll);

        var buttons = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            HorizontalAlignment = System.Windows.HorizontalAlignment.Right,
            Margin = new Thickness(14, 0, 14, 14),
        };
        buttons.Children.Add(MakeButton(lang.WindowOpenFolder, Program.OpenThemeFolder));
        buttons.Children.Add(MakeButton(lang.WindowReload, ReloadList));
        buttons.Children.Add(MakeButton(lang.WindowClose, Close));
        Grid.SetRow(buttons, 2);
        root.Children.Add(buttons);

        Content = root;
        ReloadList();
    }

    /// <summary>Kopfzeile: Hinweis links, Sprachauswahl rechts.</summary>
    private UIElement BuildHeader(Lang lang)
    {
        var head = new Grid { Margin = new Thickness(16, 14, 16, 4) };
        head.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        head.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

        var hint = new TextBlock
        {
            Text = lang.WindowHint,
            Foreground = TextDim,
            FontSize = 13,
            TextWrapping = TextWrapping.Wrap,
            VerticalAlignment = System.Windows.VerticalAlignment.Center,
        };
        Grid.SetColumn(hint, 0);
        head.Children.Add(hint);

        var langBox = new StackPanel { Orientation = Orientation.Horizontal };
        langBox.Children.Add(new TextBlock
        {
            Text = lang.WindowLanguage + ":",
            Foreground = TextDim,
            FontSize = 13,
            Margin = new Thickness(0, 0, 8, 0),
            VerticalAlignment = System.Windows.VerticalAlignment.Center,
        });

        var combo = new ComboBox { MinWidth = 130, Padding = new Thickness(6, 3, 6, 3) };
        _building = true;
        foreach (var l in Program.AllLangs())
        {
            var item = new ComboBoxItem { Content = l.DisplayName, Tag = l.Id };
            combo.Items.Add(item);
            if (l.Id == Program.CurrentLangId) combo.SelectedItem = item;
        }
        _building = false;
        combo.SelectionChanged += (_, _) =>
        {
            if (_building) return;
            if (combo.SelectedItem is ComboBoxItem it && it.Tag is string id && id != Program.CurrentLangId)
                Program.ApplyLanguage(id);   // ruft Rebuild() zurueck
        };
        langBox.Children.Add(combo);
        Grid.SetColumn(langBox, 1);
        head.Children.Add(langBox);

        Grid.SetRow(head, 0);
        return head;
    }

    private Button MakeButton(string text, Action onClick)
    {
        var b = new Button
        {
            Content = text,
            Margin = new Thickness(8, 0, 0, 0),
            Padding = new Thickness(14, 6, 14, 6),
            Background = CardBg,
            Foreground = Brushes.White,
            BorderBrush = CardEdge,
            BorderThickness = new Thickness(1),
            Cursor = Cursors.Hand,
        };
        b.Click += (_, _) => onClick();
        return b;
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
                Background = CardBg,
                BorderBrush = isActive ? Accent : CardEdge,
                BorderThickness = new Thickness(isActive ? 2 : 1),
                CornerRadius = new CornerRadius(6),
                Padding = new Thickness(12),
                Margin = new Thickness(0, 0, 0, 10),
                Cursor = Cursors.Hand,
                Tag = theme.Id,
            };

            var rows = new StackPanel();

            var headline = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 0, 0, 8) };
            headline.Children.Add(new TextBlock
            {
                Text = theme.DisplayName,
                Foreground = isActive ? Accent : Brushes.White,
                FontWeight = FontWeights.SemiBold,
                FontSize = 14,
            });
            if (isActive)
            {
                headline.Children.Add(new TextBlock
                {
                    Text = "  ● " + lang.WindowActive,
                    Foreground = Accent,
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
                    Foreground = TextDim,
                    FontSize = 12,
                    Margin = new Thickness(0, 0, 0, 8),
                    TextWrapping = TextWrapping.Wrap,
                });
            }

            var preview = new BarVisual(theme, lang) { Width = theme.Width, Height = theme.Height };
            preview.SetLevel(0.62, false);
            rows.Children.Add(new Viewbox
            {
                Child = preview,
                Stretch = Stretch.Uniform,
                MaxHeight = 92,
                HorizontalAlignment = System.Windows.HorizontalAlignment.Left,
            });

            rows.Children.Add(new TextBlock
            {
                Text = lang.WindowFile + ": themes\\" + theme.Id + ".json",
                Foreground = TextDim,
                FontSize = 11,
                Margin = new Thickness(0, 8, 0, 0),
            });

            card.Child = rows;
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
                Foreground = TextDim,
                TextWrapping = TextWrapping.Wrap,
            });
        }
    }
}
