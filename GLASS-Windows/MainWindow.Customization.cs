using System.Collections.ObjectModel;
using System.IO;
using Microsoft.Web.WebView2.Core;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using GLASS.Windows.Models;

namespace GLASS.Windows;

public partial class MainWindow
{
    private void MainWindow_CustomizationInitialized(object? sender, EventArgs e)
    {
        BookmarkButton.AddHandler(Button.ClickEvent,
            new RoutedEventHandler((_, _) => RefreshBookmarkBar()), true);

        PreviewKeyDown += (_, args) =>
        {
            if ((Keyboard.Modifiers & ModifierKeys.Control) != 0 && args.Key == Key.OemComma)
            {
                SettingsButton_Click(this, new RoutedEventArgs());
                args.Handled = true;
            }
        };
    }

    private void SettingsButton_Click(object sender, RoutedEventArgs e)
    {
        var preferences = _data.Preferences ??= new BrowserPreferences();
        SelectComboItem(ThemeBox, preferences.Theme);
        SelectComboItem(AccentBox, preferences.Accent);
        SelectComboItem(DensityBox, preferences.Density);
        SelectComboItem(SearchEngineBox, preferences.SearchEngine);
        CustomAccentBox.Text = preferences.Accent.StartsWith('#') ? preferences.Accent : "";
        SurfaceOpacitySlider.Value = Math.Clamp(preferences.SurfaceOpacity, 65, 100);
        ShowSidebarCheck.IsChecked = preferences.ShowSidebar;
        ShowBookmarksCheck.IsChecked = preferences.ShowBookmarksBar;
        RestoreSessionCheck.IsChecked = preferences.RestoreSession;
        RefreshBookmarkBar();
        if (SettingsDrawer.Visibility == Visibility.Visible)
            HideSettingsDrawer();
        else
            ShowSettingsDrawer();
    }

    private void CloseSettingsButton_Click(object sender, RoutedEventArgs e)
        => HideSettingsDrawer();

    private void ShowSettingsDrawer()
    {
        SettingsDrawer.Visibility = Visibility.Visible;
        SettingsDrawer.Opacity = 0;
        SettingsDrawerTransform.X = 24;
        var easing = new QuadraticEase { EasingMode = EasingMode.EaseOut };
        SettingsDrawer.BeginAnimation(OpacityProperty,
            new DoubleAnimation(0, 1, TimeSpan.FromMilliseconds(180)) { EasingFunction = easing });
        SettingsDrawerTransform.BeginAnimation(TranslateTransform.XProperty,
            new DoubleAnimation(24, 0, TimeSpan.FromMilliseconds(210)) { EasingFunction = easing });
    }

    private void HideSettingsDrawer()
    {
        if (SettingsDrawer.Visibility != Visibility.Visible) return;
        var easing = new QuadraticEase { EasingMode = EasingMode.EaseIn };
        var fade = new DoubleAnimation(1, 0, TimeSpan.FromMilliseconds(130)) { EasingFunction = easing };
        fade.Completed += (_, _) => SettingsDrawer.Visibility = Visibility.Collapsed;
        SettingsDrawer.BeginAnimation(OpacityProperty, fade);
        SettingsDrawerTransform.BeginAnimation(TranslateTransform.XProperty,
            new DoubleAnimation(0, 18, TimeSpan.FromMilliseconds(150)) { EasingFunction = easing });
    }

    private void ApplySettingsButton_Click(object sender, RoutedEventArgs e)
    {
        var preferences = _data.Preferences ??= new BrowserPreferences();
        preferences.Theme = SelectedComboText(ThemeBox, "Midnight");
        var customAccent = CustomAccentBox.Text.Trim();
        preferences.Accent = IsHexColor(customAccent) ? customAccent : SelectedComboText(AccentBox, "Violet");
        preferences.Density = SelectedComboText(DensityBox, "Comfortable");
        preferences.SearchEngine = SelectedComboText(SearchEngineBox, "DuckDuckGo");
        preferences.SurfaceOpacity = (int)Math.Round(SurfaceOpacitySlider.Value);
        preferences.ShowSidebar = ShowSidebarCheck.IsChecked == true;
        preferences.ShowBookmarksBar = ShowBookmarksCheck.IsChecked == true;
        preferences.RestoreSession = RestoreSessionCheck.IsChecked == true;

        ApplyPreferences();
        SaveData();
        HideSettingsDrawer();
        StatusText.Text = _isPrivate
            ? "Настройки этого приватного окна применены до его закрытия"
            : "Настройки GLASS сохранены";
    }

    private void ApplyPreferences()
    {
        var preferences = _data.Preferences ??= new BrowserPreferences();
        var palette = preferences.Theme switch
        {
            "Obsidian" => new[] { "#080B0F", "#10161C", "#18212A", "#2B3944", "#E6EEF2", "#8496A2" },
            "Frost" => new[] { "#E8EEF7", "#F5F8FD", "#FFFFFF", "#C9D4E3", "#182438", "#64748B" },
            _ => new[] { "#090A12", "#11111B", "#191827", "#302A43", "#E9E4F4", "#918AA3" }
        };

        SetBrush("GlassCanvas", palette[0]);
        var opacity = Math.Clamp(preferences.SurfaceOpacity, 65, 100) / 100d;
        SetBrush("GlassSurface", palette[1], opacity);
        SetBrush("GlassSurfaceRaised", palette[2], Math.Min(1, opacity + .04));
        SetBrush("GlassBorder", palette[3], Math.Min(1, opacity + .12));
        SetBrush("GlassText", palette[4]);
        SetBrush("GlassMuted", palette[5]);
        SetBrush("GlassHover", preferences.Theme switch
        {
            "Frost" => "#E4EBF5",
            "Obsidian" => "#222D36",
            _ => "#252039"
        });
        SetBrush("GlassSelected", preferences.Theme switch
        {
            "Frost" => "#DDE6F2",
            "Obsidian" => "#263440",
            _ => "#29223D"
        });

        var accent = preferences.Accent switch
        {
            "Cyan" => "#62D8E8",
            "Emerald" => "#67D6A0",
            "Amber" => "#F2B96B",
            "Rose" => "#F28FAF",
            "Violet" => "#A78BFA",
            _ => IsHexColor(preferences.Accent) ? preferences.Accent : "#A78BFA"
        };
        SetBrush("GlassAccent", accent);

        SidebarColumn.Width = preferences.ShowSidebar ? new GridLength(76) : new GridLength(0);
        BookmarkBarRow.Height = preferences.ShowBookmarksBar
            ? new GridLength(preferences.Density == "Compact" ? 30 : 38)
            : new GridLength(0);
        AddressBox.Padding = preferences.Density == "Compact"
            ? new Thickness(12, 5, 12, 5)
            : new Thickness(15, 9, 15, 9);
        BrowserTabs.Padding = preferences.Density == "Compact"
            ? new Thickness(3, 1, 3, 1)
            : new Thickness(4, 3, 4, 3);

        RefreshBookmarkBar();
    }

    private static void SetBrush(string key, string hex, double opacity = 1)
    {
        var color = (Color)ColorConverter.ConvertFromString(hex);
        Application.Current.Resources[key] = new SolidColorBrush(color) { Opacity = opacity };
    }

    private static bool IsHexColor(string value)
        => (value.Length == 7 || value.Length == 9)
            && value[0] == '#'
            && value.Skip(1).All(Uri.IsHexDigit);

    private void SurfaceOpacitySlider_ValueChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
    {
        if (SurfaceOpacityLabel is not null)
            SurfaceOpacityLabel.Text = $"{(int)Math.Round(e.NewValue)}%";
    }

    private static void SelectComboItem(ComboBox combo, string value)
    {
        foreach (var item in combo.Items.OfType<ComboBoxItem>())
        {
            if (string.Equals(item.Content?.ToString(), value, StringComparison.OrdinalIgnoreCase))
            {
                combo.SelectedItem = item;
                return;
            }
        }
        combo.SelectedIndex = 0;
    }

    private static string SelectedComboText(ComboBox combo, string fallback)
        => (combo.SelectedItem as ComboBoxItem)?.Content?.ToString() ?? fallback;

    private void RefreshBookmarkBar()
    {
        if (BookmarkItems is null || _data is null) return;
        BookmarkItems.ItemsSource = _data.Bookmarks.Take(10).ToList();
    }

    private void BookmarkBarItem_Click(object sender, RoutedEventArgs e)
    {
        if (sender is not Button { Tag: string url }) return;
        if (ActiveView is { } view) Navigate(view, url);
        else _ = AddTabAsync(url);
    }


    private readonly ObservableCollection<BrowserDownloadEntry> _downloadItems = new();
    private readonly HashSet<string> _reservedDownloadPaths = new(StringComparer.OrdinalIgnoreCase);

    private void InitializeDownloads()
    {
        _downloadItems.Clear();
        var changed = false;
        foreach (var item in _data.Downloads.OrderByDescending(item => item.StartedAt))
        {
            if (item.Status == "Загружается")
            {
                item.Status = "Прервано";
                changed = true;
            }
            _downloadItems.Add(item);
        }
        if (changed) SaveData();
    }

    private void DownloadsButton_Click(object sender, RoutedEventArgs e)
    {
        var window = new DownloadsWindow(_downloadItems) { Owner = this };
        window.ShowDialog();
    }

    private void Core_DownloadStarting(object? sender, CoreWebView2DownloadStartingEventArgs args)
    {
        try
        {
            var operation = args.DownloadOperation;
            var folder = Path.Combine(_appFolder, "Downloads");
            Directory.CreateDirectory(folder);

            var suggestedName = Path.GetFileName(operation.ResultFilePath);
            if (string.IsNullOrWhiteSpace(suggestedName))
                suggestedName = "download";
            foreach (var invalid in Path.GetInvalidFileNameChars())
                suggestedName = suggestedName.Replace(invalid, '_');

            var destination = CreateUniqueDownloadPath(folder, suggestedName);
            args.ResultFilePath = destination;
            args.Handled = true;

            var entry = new BrowserDownloadEntry
            {
                Name = suggestedName,
                Url = operation.Uri,
                FilePath = destination,
                StartedAt = DateTimeOffset.UtcNow,
                Status = "Загружается",
                BytesReceived = operation.BytesReceived,
                TotalBytes = ToLong(operation.TotalBytesToReceive)
            };
            _data.Downloads.Insert(0, entry);
            _downloadItems.Insert(0, entry);
            SaveData();
            StatusText.Text = _isPrivate
                ? "Файл сохранится на устройстве; история загрузок не сохраняется"
                : "Загрузка: " + suggestedName;

            operation.BytesReceivedChanged += (_, _) => Dispatcher.Invoke(() =>
            {
                entry.BytesReceived = operation.BytesReceived;
                entry.TotalBytes = ToLong(operation.TotalBytesToReceive);
            });

            operation.StateChanged += (_, _) => Dispatcher.Invoke(() =>
            {
                entry.BytesReceived = operation.BytesReceived;
                entry.TotalBytes = ToLong(operation.TotalBytesToReceive);
                entry.Status = operation.State switch
                {
                    CoreWebView2DownloadState.Completed => "Завершено",
                    CoreWebView2DownloadState.Interrupted => "Прервано",
                    _ => "Загружается"
                };
                SaveData();
                StatusText.Text = entry.Status + ": " + entry.Name;
            });
        }
        catch (Exception ex)
        {
            args.Cancel = true;
            StatusText.Text = "Не удалось начать загрузку: " + ex.Message;
        }
    }

    private static long ToLong(ulong? value)
        => value.HasValue ? (long)Math.Min(value.Value, (ulong)long.MaxValue) : 0;

    private string CreateUniqueDownloadPath(string folder, string fileName)
    {
        var name = Path.GetFileNameWithoutExtension(fileName);
        var extension = Path.GetExtension(fileName);
        for (var index = 0; index < 10000; index++)
        {
            var candidateName = index == 0 ? fileName : $"{name} ({index}){extension}";
            var candidate = Path.Combine(folder, candidateName);
            if (!File.Exists(candidate) && _reservedDownloadPaths.Add(candidate))
                return candidate;
        }

        var fallback = Path.Combine(folder, $"{Guid.NewGuid():N}{extension}");
        _reservedDownloadPaths.Add(fallback);
        return fallback;
    }

    private string GetSearchUrlPrefix()
        => (_data.Preferences?.SearchEngine ?? "DuckDuckGo") switch
        {
            "Google" => "https://www.google.com/search?q=",
            "Bing" => "https://www.bing.com/search?q=",
            "Brave Search" => "https://search.brave.com/search?q=",
            _ => "https://duckduckgo.com/?q="
        };
}

